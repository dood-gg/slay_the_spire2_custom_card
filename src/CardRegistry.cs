using System.Reflection;
using System.Reflection.Emit;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// 札ごとに C# の型を作って ModelDb に登録する。
///
/// ゲームは「1 枚のカード = 1 つの CardModel 派生型」で、ModelId も型名から作る（ModelDb.GetId(Type)）。
/// サイトの札はデータなので、Reflection.Emit で <see cref="DoodCardBase"/> を継承した空の型を 1 枚ずつ定義し、
/// 公開の引数なしコンストラクタの中で base(uid) を呼ぶだけにする（Activator.CreateInstance が要求する形）。
///
/// 登録の流れ（mod の初期化の時点＝ModelDb.Init / AssemblyInfo.Init / Preload より前でだけ安全）:
///   1. 型を全部作る
///   2. ModManager.AssociateAssemblyWithMod(ModId, **生成された型の type.Assembly**) — mod の assemblies に入るので、
///      ゲーム自身が ModelDb.Init（ReflectionHelper.ModTypes 経由）で型を生成・登録し、AssemblyInfo.ModMap で「この mod の型」と分かる。
///      ※ AssemblyBuilder そのものを渡しても、型の Assembly は内部の RuntimeAssembly で別オブジェクトなので ModMap に当たらず、
///        ContentSorter が「not associated with any mod」を型ごとに書く（2026-12-17 に踏んだ）。
///      ※ 紐付けたうえで ModelDb.Inject もすると二重登録（DuplicateModelException）で起動が止まる。Inject は紐付けに失敗したときだけ。
///   3. ModHelper.AddModelToPool（プールが AllCards を作るときに ConcatModelsFromMods で足す）
/// </summary>
internal static class CardRegistry
{
    private static readonly Dictionary<string, CardDef> ByUid = new();
    private static readonly Dictionary<string, Type> TypeByUid = new();

    public static CardDef? Lookup(string uid) => ByUid.TryGetValue(uid, out var d) ? d : null;
    public static int Count => TypeByUid.Count;

    /// <summary>登録済みの札の正規インスタンス（ModelDb に入っているもの）。図鑑などの表示用</summary>
    public static IEnumerable<CardModel> CanonicalCards()
    {
        foreach (Type t in TypeByUid.Values)
        {
            CardModel? card = null;
            try { card = ModelDb.GetByIdOrNull<CardModel>(ModelDb.GetId(t)); } catch { /* 未登録 */ }
            if (card != null) yield return card;
        }
    }

    public static Type PoolTypeFor(CardDef d)
    {
        if (d.CardType == "STATUS") return typeof(StatusCardPool);
        return d.CardColor switch
        {
            "IRONCLAD" => typeof(IroncladCardPool),
            "SILENT" => typeof(SilentCardPool),
            "DEFECT" => typeof(DefectCardPool),
            "NECROBINDER" => typeof(NecrobinderCardPool),
            "REGENT" => typeof(RegentCardPool),
            "CURSE" => typeof(CurseCardPool),
            _ => typeof(ColorlessCardPool),
        };
    }

    public static int RegisterAll(IReadOnlyList<CardDef> cards)
    {
        if (cards.Count == 0) return 0;
        var asmName = new AssemblyName("slay_the_spire2_original_card_maker.Generated");
        var ab = AssemblyBuilder.DefineDynamicAssembly(asmName, AssemblyBuilderAccess.Run);
        var mb = ab.DefineDynamicModule("slay_the_spire2_original_card_maker.Generated");
        ConstructorInfo baseCtor = typeof(DoodCardBase).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(string) }, null)
            ?? throw new InvalidOperationException("DoodCardBase(string) constructor not found");

        // 1. 型を作る
        var created = new List<(CardDef Def, Type Type)>();
        foreach (var def in cards)
        {
            if (ByUid.ContainsKey(def.Uid)) continue;
            try
            {
                var tb = mb.DefineType("slay_the_spire2_original_card_maker.Generated." + def.TypeName,
                    TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class | TypeAttributes.BeforeFieldInit,
                    typeof(DoodCardBase));
                var ctor = tb.DefineConstructor(
                    MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName,
                    CallingConventions.Standard, Type.EmptyTypes);
                ILGenerator il = ctor.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldstr, def.Uid);
                il.Emit(OpCodes.Call, baseCtor);
                il.Emit(OpCodes.Ret);
                Type t = tb.CreateType() ?? throw new InvalidOperationException("CreateType returned null");

                // ID の形を確かめる（セーブに残る文字列。想定と違えば登録しない）
                ModelId id = ModelDb.GetId(t);
                if (id.Category != "CARD" || id.Entry != def.Entry)
                {
                    Log.Warn($"[slay_the_spire2_original_card_maker] unexpected id {id} for {def.TypeName}; skipped");
                    continue;
                }
                ByUid[def.Uid] = def;
                created.Add((def, t));
            }
            catch (Exception e)
            {
                Log.Warn($"[slay_the_spire2_original_card_maker] card '{def.Name}' ({def.Id}) could not be defined: {e.Message}");
            }
        }
        if (created.Count == 0) return 0;

        // 2. 生成された型の実アセンブリを mod に紐付ける（ゲームが ModelDb.Init で登録し、ModMap でこの mod の型と分かる）
        bool associated = false;
        try
        {
            Assembly runtimeAsm = created[0].Type.Assembly;
            ModManager.AssociateAssemblyWithMod(ModEntry.ModId, runtimeAsm);
            associated = true;
            Log.Info($"[slay_the_spire2_original_card_maker] generated assembly associated with {ModEntry.ModId}: {runtimeAsm.GetName().Name} ({created.Count} types)");
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] AssociateAssemblyWithMod failed; injecting types directly: {e.Message}");
        }

        // 3. プールへ（紐付けに失敗したときだけ自分で ModelDb.Inject）
        int ok = 0;
        foreach (var (def, t) in created)
        {
            try
            {
                if (!associated) ModelDb.Inject(t);
                ModHelper.AddModelToPool(PoolTypeFor(def), t);
                TypeByUid[def.Uid] = t;
                ok++;
            }
            catch (Exception e)
            {
                ByUid.Remove(def.Uid);
                Log.Warn($"[slay_the_spire2_original_card_maker] card '{def.Name}' ({def.Id}) could not be registered: {e.Message}");
            }
        }
        Log.Info($"[slay_the_spire2_original_card_maker] registered {ok}/{cards.Count} cards");
        return ok;
    }
}
