#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Server.Core.Services.Modding.Custom;
using System.IO;
using System.Text.Json;
using System;
using Version = SemanticVersioning.Version;
using Range = SemanticVersioning.Range;
using IOPath = System.IO.Path;
using SPTarkov.Server.Core.Models.Spt.Bundles;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

[assembly: System.Reflection.AssemblyVersion("2.0.2.0")]
namespace Denmarino.MP5K.Server;

public sealed class Metadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.denmarino.mp5k";
    public string Name { get; init; } = "MP5Enhanced";
    public string Author { get; init; } = "Denmarino";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("2.0.2");
    public Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "All rights reserved";
}

[Injectable(InjectionType.Singleton, OnLoadOrder.Preload)]
public sealed partial class Plugin(TemplateTable templates, CustomItemService customItems, ISptLogger<Plugin> logger) : IOnLoad
{
    public const string Mag = "6944d10f51a63ba8cc230001";
    public const string MagAmmo = "6944d10f51a63ba8cc230002";
    public const string MagOffer = "6944d10f51a63ba8cc230010";
    public const string Mag30 = "5926c3b286f774640d189b6b";
    public const string MagKey = "dm_mp5_hkp40.bundle";
    public const string MagDep = "assets/content/items/mods/magazines/mag_mp5_hk_std_curved_9x19_30.bundle";
    public const string Mp5Gun = "5926bb2186f7744b1c6c6e60";
    public const string KurtzGun = "5d2f0d8048f0356c925bc3b0";

    public const string FullReceiver="5926c0df86f77462f647f764";
    public const string SureGuard="6944d10f51a63ba8cc240001";
    public const string SureOffer="6944d10f51a63ba8cc240010";
    public const string SureKey="dm_mp5_sf328lmf.bundle";
    public const string LightDonor="5a7b483fe899ef0016170d15";
    private string? RegisterSureFire()
    {
        var items=templates.Items;
        if(items.ContainsKey(SureGuard)) return "Конфликт ID 328LMF.";
        var native=NativeSlot(items,FullReceiver,GuardSlot);
        if(native==null || ReadFilter(native) is not { } guardFilter ||
           !guardFilter.Filter!.Contains(GuardDonor) ||
           !items.TryGetValue(GuardDonor,out var guard) || guard.Properties?.Prefab?.Path!=GuardDependency)
            return "Отсутствует штатный слот или шаблон цевья MP5.";
        var card=Cards.Sure;
        var result=customItems.CreateItemFromClone(new NewItemFromCloneDetails {
            ItemTplToClone=GuardDonor,ParentId="55818a104bdc2db9688b4569",NewId=SureGuard,
            NewItemName="dm_mp5_sf328lmf",AddToHandbook=true,HandbookParentId="5b5f75e486f77447ec5d7712",
            HandbookPriceRoubles=19000,AddToFleaPriceDb=true,FleaPriceRoubles=19000,AddToWeaponShelf=false,
            Locales=new(){["en"]=card.English(),["ru"]=card.Russian()},
            OverrideProperties=new TemplateItemProperties {
                Name="dm_mp5_sf328lmf",ShortName=card.Short,Description=card.DescriptionEn,
                Weight=.302,Ergonomics=9,Recoil=-1,Width=2,Height=1,Slots=Array.Empty<Slot>(),
                CanSellOnRagfair=false,CanRequireOnRagfair=false,
                Prefab=new Prefab{Path=SureKey,Rcid=""}
            }
        },typeof(Plugin).Assembly);
        if(!result.Success) return string.Join(", ",result.Errors);
        items[SureGuard].Properties!.Slots=Array.Empty<Slot>();
        var rec=items[FullReceiver].Properties!;
        var updated=ReplaceFilter(native,guardFilter,guardFilter.Filter!.Append(new MongoId(SureGuard)).ToHashSet());
        rec.Slots=rec.Slots!.Select(s=>s.Name==GuardSlot?updated:s).ToArray();
        return null;
    }

    private string? RegisterMag()
    {
        var items=templates.Items;
        if (items.ContainsKey(Mag)) return "ID HKP-40 уже занят.";
        if (!items.TryGetValue(Mag30,out var donor) || donor.Properties?.Prefab?.Path!=MagDep ||
            donor.Properties.Cartridges?.ToArray() is not {Length:1} stacks ||
            stacks[0].Name!="cartridges" || stacks[0].MaxCount!=30 || ReadFilter(stacks[0]) is not { } ammo)
            return "Не найден штатный магазин MP5 на 30 патронов.";
        // Validate both hosts before changing either filter. MP5SD uses the Navy template.
        var pending=new List<(TemplateItemProperties,Slot[])>();
        foreach(var id in new[]{Mp5Gun,KurtzGun})
        {
            var slot=NativeSlot(items,id,"mod_magazine");
            if (slot==null || ReadFilter(slot) is not { } filter || !filter.Filter!.Contains(Mag30))
                return "Проверьте mod_magazine у "+id;
            var props=items[id].Properties!;
            var updated=ReplaceFilter(slot,filter,filter.Filter.Append(new MongoId(Mag)).ToHashSet());
            pending.Add((props,props.Slots!.Select(s=>s.Name=="mod_magazine"?updated:s).ToArray()));
        }
        var stack=ReplaceFilter(stacks[0],ammo,ammo.Filter!.ToHashSet()) with {
            Id=new MongoId(MagAmmo),Parent=new MongoId(Mag),MaxCount=40
        };
        var card=Cards.Magazine;
        var result=customItems.CreateItemFromClone(new NewItemFromCloneDetails {
            ItemTplToClone=Mag30,ParentId="5448bc234bdc2d3c308b4569",NewId=Mag,
            NewItemName="dm_mp5_hkp40",AddToHandbook=true,HandbookParentId="5b5f754a86f774094242f19b",
            HandbookPriceRoubles=6750,AddToFleaPriceDb=true,FleaPriceRoubles=6750,AddToWeaponShelf=false,
            Locales=new(){["en"]=card.English(),["ru"]=card.Russian()},
            OverrideProperties=new TemplateItemProperties {
                Name="dm_mp5_hkp40",ShortName=card.Short,Description=card.DescriptionEn,
                Weight=.24,Ergonomics=-6,Width=1,Height=2,ExtraSizeDown=1,
                LoadUnloadModifier=5,MalfunctionChance=.05,Cartridges=new[]{stack},
                Prefab=new Prefab {Path=MagKey,Rcid=""}
            }
        },typeof(Plugin).Assembly);
        if(!result.Success) return string.Join(", ",result.Errors);
        if(items[Mag].Properties?.Cartridges?.SingleOrDefault()?.MaxCount!=40)
            return "Ошибка вместимости HKP-40.";
        foreach(var (props,slots) in pending) props.Slots=slots;
        return null;
    }

    private const string Receiver = "5d2f261548f03576f500e7b7";
    private const string SlotId = "69211ab853d24a20864b45ca";
    private const string Muzzle = "mod_muzzle";
    private const string Standard = "5926c0df86f77462f647f764";
    private const string Stock = "mod_stock";
    private const string A2 = "5926d3c686f77410de68ebc8";
    private const string A3 = "5926d40686f7740f152b6b7e";
    private const string Cap = "5d2f25bc48f03502573e5d85";

    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var magDir=IOPath.GetDirectoryName(typeof(Plugin).Assembly.Location);
        if (!string.IsNullOrEmpty(magDir))
        {
            var error=await CheckFilesAsync(magDir,SureKey,GuardDependency,cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            error ??= RegisterSureFire();
            if(error==null) logger.Info("[MP5 Enhanced] SureFire 328LMF зарегистрировано для MP5.");
            else logger.Warning("[MP5 Enhanced] 328LMF: "+error);
            var utgError=await CheckFilesAsync(magDir,UtgKey,GuardDependency,cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            utgError ??= RegisterUtg();
            if(utgError==null) logger.Info("[MP5 Enhanced] UTG PRO Extended зарегистрировано для MP5.");
            else logger.Warning("[MP5 Enhanced] UTG PRO Extended: "+utgError);
            // MP5SD is independent of the optional MP5K receiver edits.
            var sdError=await CheckFilesAsync(magDir,SdKey,GuardDependency,cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            sdError ??= RegisterGuard(SdGuard);
            if(sdError==null) logger.Info("[MP5 Enhanced] SD Tri-Rail зарегистрировано для MP5SD.");
            else logger.Warning("[MP5 Enhanced] SD Tri-Rail: "+sdError);
            var magError=await CheckFilesAsync(magDir,MagKey,MagDep,cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            magError ??= RegisterMag();
            if(magError==null) logger.Info("[MP5 Enhanced] HKP-40 зарегистрирован для MP5 и MP5K.");
            else logger.Warning("[MP5 Enhanced] HKP-40: "+magError);
        }
        var message = Apply(templates.Items, out bool ok);
        if (ok) logger.Info("[MP5 Enhanced] " + message);
        else logger.Warning("[MP5 Enhanced] " + message);
        if (ok)
        {
            string? folder = IOPath.GetDirectoryName(typeof(Plugin).Assembly.Location);
            foreach (var spec in Models)
            {
                string? warning = string.IsNullOrEmpty(folder)
                    ? "Не определена папка серверной DLL."
                    : await CheckFilesAsync(folder, spec.Bundle, CapBundle, cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                if (warning == null) warning = RegisterStock(spec);
                if (warning == null) logger.Info($"[MP5 Enhanced] {spec.Label} зарегистрирован.");
                else logger.Warning($"[MP5 Enhanced] {spec.Label}: {warning}");
            }
            if (!string.IsNullOrEmpty(folder))
            {
                var railError = await CheckFilesAsync(folder, Rail.Bundle, CapBundle, cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                railError ??= RegisterRail();
                if (railError == null) logger.Info("[MP5 Enhanced] HK MP5K Stock Picatinny adapter зарегистрирован.");
                else logger.Warning("[MP5 Enhanced] MP5K 1913: " + railError);
                var mountError = await CheckFilesAsync(folder,MicroKey,MicroDep,cancellationToken).ConfigureAwait(false);
                mountError ??= RegisterMicro();
                if(mountError==null) logger.Info("[MP5 Enhanced] K-Micro зарегистрировано.");
                else logger.Warning("[MP5 Enhanced] K-Micro: "+mountError);
                foreach (var spec in Handguards)
                {
                    var error = await CheckFilesAsync(folder, spec.Bundle, spec.Dependency, cancellationToken).ConfigureAwait(false);
                    cancellationToken.ThrowIfCancellationRequested();
                    error ??= RegisterGuard(spec);
                    if (error==null) logger.Info($"[MP5 Enhanced] {spec.Label} зарегистрировано. " +
                        (spec.FixedGrip ? "Два боковых слота M-LOK." : "Два боковых слота и один нижний."));
                    else logger.Warning($"[MP5 Enhanced] {spec.Label}: {error}");
                }
            }
        }
    }

    private static SlotFilter? ReadFilter(Slot? slot)
    {
        var filters = slot?.Properties?.Filters?.ToArray();
        return filters is { Length: 1 } && filters[0].Locked != true &&
               filters[0].Filter is { Count: > 0 } ? filters[0] : null;
    }

    private static Slot ReplaceFilter(Slot slot, SlotFilter filter, HashSet<MongoId> ids) =>
        slot with { Properties = slot.Properties! with {
            Filters = new[] { filter with { Filter = ids } }
        } };

    internal static string Apply(Dictionary<MongoId, TemplateItem> items, out bool ok)
    {
        ok = false;
        if (!items.TryGetValue(Receiver, out var kurtz) || kurtz.Properties?.Slots is not { } original ||
            !items.TryGetValue(Standard, out var navy) || navy.Properties?.Slots is not { } donor)
            return "Не найдены штатные ресиверы MP5 и MP5K. Изменений нет.";

        var slots = original.ToList();
        var muzzleSlots = donor.Where(s => s.Name == Muzzle).ToArray();
        if (muzzleSlots.Length != 1 || ReadFilter(muzzleSlots[0]) is not { } sourceFilter)
            return "Не удалось прочитать дульный слот обычной MP5. Изменений нет.";
        var adapters = sourceFilter.Filter!.ToHashSet();
        if (!adapters.All(items.ContainsKey))
            return "В фильтре MP5 есть отсутствующие предметы. Изменений нет.";

        // Сохраняем идентификатор 1.0 и делаем слот необязательным для старых сборок.
        // Модификации следующего уровня задаются самими втулками, как у обычной MP5.
        int mi = slots.FindIndex(s => s.Name == Muzzle);
        var own = new MongoId(SlotId);
        if (slots.Count(s => s.Name == Muzzle) > 1 || slots.Any(s => s.Name != Muzzle && s.Id == own))
            return "Обнаружен конфликт слотов MP5K. Изменений нет.";
        if (mi < 0 || slots[mi].Id == own)
        {
            var mod = ReplaceFilter(muzzleSlots[0], sourceFilter, adapters) with {
                Id = own, Parent = kurtz.Id, Required = false
            };
            if (mi < 0) slots.Add(mod);
            else slots[mi] = mod;
        }
        else
        {
            // Оставляем собственные разрешения стороннего мода в его слоте.
            var other = slots[mi];
            if (other.Required == true || ReadFilter(other) is not { } filter)
                return "Чужой обязательный или нестандартный mod_muzzle. Изменений нет.";
            slots[mi] = ReplaceFilter(other, filter, filter.Filter!.Union(adapters).ToHashSet());
        }

        int si = slots.FindIndex(s => s.Name == Stock);
        var stockDonors = donor.Where(s => s.Name == Stock).ToArray();
        var supported = new List<string>();
        if (si >= 0 && slots.Count(s => s.Name == Stock) == 1 &&
            ReadFilter(slots[si]) is { } baseStock && baseStock.Filter!.Contains(Cap) &&
            stockDonors.Length == 1 && ReadFilter(stockDonors[0])?.Filter is { } allowed)
        {
            var ids = baseStock.Filter!.ToHashSet();
            foreach (var (label, id) in new[] { ("A2", A2), ("A3", A3) })
            {
                var tpl = new MongoId(id);
                if (!allowed.Contains(tpl) || !items.TryGetValue(tpl, out var part) ||
                    part.Properties == null || part.Properties.ConflictingItems?.Contains(kurtz.Id) == true ||
                    kurtz.Properties.ConflictingItems?.Contains(tpl) == true) continue;
                ids.Add(tpl);
                supported.Add(label);
            }
            if (supported.Count > 0) slots[si] = ReplaceFilter(slots[si], baseStock, ids);
        }
        kurtz.Properties.Slots = slots;
        ok = supported.Count > 0;
        return $"MP5K: дульный слот MP5 ({adapters.Count}), " +
            (ok ? $"mod_stock — {string.Join(", ", supported)} и штатный End Cap."
                : "A2 и A3 пропущены. Проверьте шаблоны и фильтр mod_stock.");
    }
    public sealed record StockModel(string Id, string PartName, string Label, string OfferPrefix, ItemCard Card)
    {
        public string Bundle => PartName + ".bundle";
        public string Offer(int index) => OfferPrefix + index.ToString("x1");
        public string NameEn => Card.En;
        public string NameRu => Card.Ru;
        public string TextEn => Card.DescriptionEn;
        public string TextRu => Card.DescriptionRu;
    }
    public static readonly StockModel Classic = new(
        "6944d10f51a63ba8cc140001", "dm_mp5k_classic", "K-Classic", "6944d10f51a63ba8cc14001", Cards.Classic);
    public static readonly StockModel BtStock = new(
        "6944d10f51a63ba8cc220001", "dm_mp5k_bt20151", "BT-20151", "6944d10f51a63ba8cc22001", Cards.BtStock);
    public static IEnumerable<StockModel> Models { get { yield return Classic; yield return BtStock; } }
    private const string Donor = A3;

    public static NewItemFromCloneDetails StockDetails(StockModel spec)
    {
        var en = new LocaleDetails {
            Name = spec.NameEn, ShortName = spec.Card.Short, Description = spec.TextEn
        };
        return new NewItemFromCloneDetails {
            ItemTplToClone = Donor, ParentId = "55818a594bdc2db9688b456a",
            NewId = spec.Id, NewItemName = spec.PartName, AddToHandbook = true,
            HandbookParentId = "5b5f757486f774093e6cb507", HandbookPriceRoubles = 16000,
            AddToFleaPriceDb = true, FleaPriceRoubles = 16000, AddToWeaponShelf = false,
            Locales = new() {
                ["en"] = en,
                ["ru"] = new LocaleDetails {
                    Name = spec.NameRu, ShortName = spec.Card.Short, Description = spec.TextRu
                }
            },
            OverrideProperties = new TemplateItemProperties {
                Name = spec.PartName, ShortName = en.ShortName, Description = en.Description,
                Weight = spec == BtStock ? 0.346 : 0.48, Foldable = false, Recoil = spec == BtStock ? -22 : -23, Ergonomics = spec == BtStock ? 8 : 7,
                Prefab = new Prefab { Path = spec.Bundle, Rcid = "" }
            }
        };
    }

    public const string Grip = "6944d10f51a63ba8cc200001";
    public const string GripKey = "dm_mp5k_kmlok.bundle";
    public const string GripDep = "assets/content/items/mods/handguards/handguard_mp5k_hk_kurtz_grip_std.bundle";
    public const string GripOffer = "6944d10f51a63ba8cc200010";
    public const string Micro = "6944d10f51a63ba8cc210001";
    public const string MicroKey = "dm_mp5k_micro.bundle";
    public const string MicroDep = "assets/content/items/mods/mounts/mount_hk_mfi_universal.bundle";
    public const string Mfi = "5926dad986f7741f82604363";
    public const string MicroOffer = "6944d10f51a63ba8cc210010";
    public const string MicroSlot = "6944d10f51a63ba8cc210002";
    public const string MicroLabel = "K-Micro";
    private static readonly string[] SmallOptics = {
        "570fd721d2720bc5458b4596","57ae0171245977343c27bfcf", // MRS, PK-06
        "58d39d3d86f77445bb794ae7","616554fe50224f204c1da2aa", // Micro, H-2
        "615d8d878004cc50514c3233","577d128124597739d65d0e56", // ACRO, FastFire
        "58d2664f86f7747fec5834f6","5b31163c5acfc400153b71cb", // DeltaPoint, ROMEO
        "5a33b652c4a28232996e407c","5a33b2c9c4a282000c5a9511"  // RMR high / low
    };
    private string? RegisterMicro()
    {
        var items=templates.Items;
        if(items.ContainsKey(Micro)) return "Конфликт ID крепления.";
        var parent=NativeSlot(items,Receiver,"mod_mount");
        var donor=NativeSlot(items,Mfi,"mod_scope");
        if(parent==null || donor==null || ReadFilter(parent) is not { } mount ||
           !mount.Filter!.Contains(Mfi) || ReadFilter(donor) is not { } scope ||
           items[Mfi].Properties?.Prefab?.Path!=MicroDep) return "Не найдено крепление MFI или слот MP5K.";
        var allowed=SmallOptics.Select(x=>new MongoId(x)).Where(x=>scope.Filter!.Contains(x)
            && items.TryGetValue(x,out var part) && part.Properties!=null
            && part.Properties.ConflictingItems?.Contains(Receiver)!=true
            && part.Properties.ConflictingItems?.Contains(Micro)!=true
            && items[Receiver].Properties?.ConflictingItems?.Contains(x)!=true).ToHashSet();
        if(allowed.Count==0) return "Нет совместимых прицелов.";
        var nested=ReplaceFilter(donor,scope,allowed) with {
            Id=new MongoId(MicroSlot),Parent=new MongoId(Micro),Required=false
        };
        var card=Cards.Micro;
        var details=new NewItemFromCloneDetails {
            ItemTplToClone=Mfi,ParentId="55818b224bdc2dde698b456f",
            NewId=Micro,NewItemName="dm_mp5k_micro",AddToHandbook=true,
            HandbookParentId="5b5f755f86f77447ec5d770e",HandbookPriceRoubles=6000,
            AddToFleaPriceDb=true,FleaPriceRoubles=6000,AddToWeaponShelf=false,
            Locales=new(){["en"]=card.English(),["ru"]=card.Russian()},
            OverrideProperties=new TemplateItemProperties {
                Name="dm_mp5k_micro",ShortName=card.Short,Description=card.DescriptionEn,
                Weight=0.042,Ergonomics=0,Recoil=0,Slots=new[]{nested},
                Prefab=new Prefab {Path=MicroKey,Rcid=""}
            }
        };
        var result=customItems.CreateItemFromClone(details,typeof(Plugin).Assembly);
        if(!result.Success) return string.Join(", ",result.Errors);
        if(ReadFilter(NativeSlot(items,Micro,"mod_scope"))?.Filter?.SetEquals(allowed)!=true)
            return "Ошибка слота прицела.";
        var props=items[Receiver].Properties!;
        props.Slots=props.Slots!.Select(s=>s.Name=="mod_mount" ?
            ReplaceFilter(s,mount,mount.Filter.Append(new MongoId(Micro)).ToHashSet()) : s).ToArray();
        return null;
    }

    public const string SdReceiver="5926f2e086f7745aae644231";
    public const string SdOriginal="5926f34786f77469195bfe92";
    public const string SdId="6944d10f51a63ba8cc250001";
    public const string SdKey="dm_mp5sd_bt_trirail.bundle";
    public const string SdOffer="6944d10f51a63ba8cc250010";
    public static readonly Handguard SdGuard = new(SdId,"SD Tri-Rail","dm_mp5sd_bt_trirail",SdKey,SdOffer,136,17000);

    public const string TriRail = "6944d10f51a63ba8cc150001";
    public const string GuardDonor = "5a9548c9159bd400133e97b3";
    public const string GuardOriginal = "5d2f259b48f0355a844acd74";
    public const string GuardKey = "dm_mp5k_bt21573.bundle";
    public const string GuardName = "dm_mp5k_bt21573";
    public const string GuardDependency = "assets/content/items/mods/handguards/handguard_mp5_bt_tl_99_3x_nar.bundle";
    private const string GuardSlot = "mod_handguard";
    // BT-21573 only. These grips intersect the 30-round magazine.
    private static readonly HashSet<string> LongGrips = new() {
        "588226d124597767ad33f787", "588226dd24597767ad33f789", // AFG BLK, FDE
        "588226e62459776e3e094af7", "588226ef24597767af46e39c", // AFG FG, OD
        "5b057b4f5acfc4771e1bd3e9", "655df24fdf80b12750626d0a", // SE-5
        "59f8a37386f7747af3328f06", "5f6340d3ca442212f4047eb2", // Shift, SFG
        "5c1bc5af2e221602b412949b" // RK-2
    };
    private static readonly string[] GuardRails = { "mod_foregrip", "mod_tactical_000", "mod_tactical_001" };

    public const string Midwest = "6944d10f51a63ba8cc170001";
    public const string MiDonor = "5c5db5fc2e2216000f1b2842";
    public const string MiKey = "dm_mp5k_mi_sp89m.bundle";
    public const string MiOffer = "6944d10f51a63ba8cc170010";
    public const string MiniRail = "669a6a4a525be1d2d004b8eb";
    private static readonly string[] MlokSlots = { "mod_foregrip", "mod_mount_000", "mod_mount_001" };
    private static readonly string[] ShortGrips = {
        "665d5d9e338229cfd6078da1","665edce564fb556f940ab32a",
        "651a8bf3a8520e48047bf708","651a8e529829226ceb67c319"
    };
    public sealed record Handguard(string Id,string Label,string Name,string Bundle,string Offer,int Usd,int Roubles)
    {
        public bool FixedGrip => Id==Grip;
        public bool Mlok => Id==Midwest || FixedGrip;
        public string Dependency => FixedGrip ? GripDep : GuardDependency;
        public string Donor => FixedGrip ? GuardOriginal : GuardDonor;
        public string SlotId(int index) => Id[..^1] + (index+2);
    }
    public static IEnumerable<Handguard> Handguards {
        get {
            yield return new(TriRail,"BT-21573",GuardName,GuardKey,Offers.GuardOffer,96,12000);
            yield return new(Midwest,"MI-SP89M","dm_mp5k_mi_sp89m",MiKey,MiOffer,88,11000);
            yield return new(Grip,"K-MLOK","dm_mp5k_kmlok",GripKey,GripOffer,72,9000);
        }
    }

    private string? RegisterGuard(Handguard spec)
    {
        var items = templates.Items;
        if (items.ContainsKey(spec.Id)) return "Конфликт ID цевья.";
        bool sd = spec.Id==SdId;
        string host = sd ? SdReceiver : Receiver;
        string factory = sd ? SdOriginal : GuardOriginal;
        if (!items.TryGetValue(host, out var rec) || rec.Properties?.Slots is not { } current ||
            !items.ContainsKey(factory)) return "Нет штатного цевья или ресивера " + (sd ? "MP5SD." : "MP5K.");
        var slots = current.ToList();
        int idx = slots.FindIndex(s => s.Name == GuardSlot);
        if (idx < 0 || slots.Count(s=>s.Name == GuardSlot)!=1 || ReadFilter(slots[idx]) is not { } filter ||
            !filter.Filter!.Contains(factory)) return "Проверьте фильтр mod_handguard.";
        if (!items.TryGetValue(spec.Donor, out var template) || template.Properties?.Slots is not { } original ||
            template.Properties.Prefab?.Path != spec.Dependency) return "Не найдено исходное цевьё.";
        var slotNames=spec.FixedGrip ? MlokSlots[1..] : spec.Mlok ? MlokSlots : GuardRails;
        var source=original;
        if (spec.Mlok)
        {
            if (!items.TryGetValue(MiDonor,out var mi) || mi.Properties?.Slots is not { } mlokSource)
                return "Нет штатного цевья Midwest для MPX.";
            source=mlokSource;
        }
        var rails = new List<Slot>();
        for (int i=0; i<slotNames.Length; ++i)
        {
            var choices = source.Where(s => s.Name == slotNames[i]).ToArray();
            if (choices.Length != 1 || ReadFilter(choices[0]) is not { } donorFilter)
                return "Не найден слот " + slotNames[i] + ".";
            var allowed = donorFilter.Filter!.Where(items.ContainsKey).ToHashSet();
            // SD lower rail accepts only EFT foregrips, even when the donor is expanded.
            if (sd && slotNames[i]=="mod_foregrip")
                allowed.RemoveWhere(id=>items[id].Parent.ToString()!="55818af64bdc2d5b648b4570");
            if (spec.Id==TriRail && slotNames[i]=="mod_foregrip")
            {
                // One bottom anchor. Keep the slot ID for existing builds.
                if (ReadFilter(NativeSlot(items,GuardDonor,"mod_tactical_000"))?.Filter is not { } lights)
                    return "Нет списка тактических устройств B&T.";
                allowed.UnionWith(lights.Where(items.ContainsKey));
                allowed.RemoveWhere(x=>LongGrips.Contains(x.ToString()));
            }
            if (spec.Mlok)
            {
                // Short side windows accept a single small Magpul section per side.
                allowed.RemoveWhere(x => slotNames[i]=="mod_foregrip" ? !ShortGrips.Contains(x.ToString()) : x.ToString()!=MiniRail);
            }
            if (allowed.Count==0) return "Нет доступных модулей для " + slotNames[i] + ".";
            rails.Add(ReplaceFilter(choices[0],donorFilter,allowed) with {
                Id = new MongoId(spec.SlotId(i)), Parent = new MongoId(spec.Id), Required = false
            });
        }
        var card = sd ? Cards.Sd : spec.FixedGrip ? Cards.Grip : spec.Mlok ? Cards.Midwest : Cards.Bt;
        var en = card.English();
        var details = new NewItemFromCloneDetails {
            ItemTplToClone = spec.Donor, ParentId = "55818a104bdc2db9688b4569",
            NewId = spec.Id, NewItemName = spec.Name, AddToHandbook = true,
            HandbookParentId = "5b5f75e486f77447ec5d7712", HandbookPriceRoubles = spec.Roubles,
            AddToFleaPriceDb = true, FleaPriceRoubles = spec.Roubles, AddToWeaponShelf = false,
            Locales = new() { ["en"] = en, ["ru"] = card.Russian() },
            OverrideProperties = new TemplateItemProperties {
                Name = spec.Name, ShortName = en.ShortName, Description = en.Description,
                Weight = sd ? 0.248 : spec.FixedGrip ? 0.235 : spec.Mlok ? 0.074 : 0.162,
                Ergonomics = sd ? 7 : spec.FixedGrip ? 12 : spec.Mlok ? 9 : 8,
                Recoil = sd ? -2 : spec.FixedGrip ? -3 : spec.Mlok ? 0 : -1, Slots = rails,
                Prefab = new Prefab { Path = spec.Bundle, Rcid = "" }
            }
        };
        var result = customItems.CreateItemFromClone(details,typeof(Plugin).Assembly);
        if (!result.Success) return spec.Label + ": " + string.Join(", ",result.Errors);
        if (!items.TryGetValue(spec.Id,out var guard) || guard.Properties?.Prefab?.Path != spec.Bundle ||
            guard.Properties.Slots?.Count()!=slotNames.Length) return "Проверьте шаблон " + spec.Label + ".";
        slots[idx] = ReplaceFilter(slots[idx], filter, filter.Filter!.Append(new MongoId(spec.Id)).ToHashSet());
        rec.Properties.Slots = slots;
        return null;
    }

    private const string CapBundle = "assets/content/items/mods/stocks/stock_mp5k_hk_kurtz_end_cap.bundle";

    // На Preload результат BundleLoader.GetBundle не гарантирует наличие записи.
    // Проверяем данные именно этого мода и оставляем загрузку модели самому SPT.
    public static async Task<string?> CheckFilesAsync(string folder, string bundle, string dependency, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var manifestFile = IOPath.Combine(folder, "bundles.json");
        var modelFile = IOPath.Combine(folder, "bundles", bundle);
        try
        {
            if (!File.Exists(manifestFile)) return "Нет файла " + manifestFile;
            var manifest = JsonSerializer.Deserialize<BundleManifest>(
                await File.ReadAllTextAsync(manifestFile, ct).ConfigureAwait(false),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var matches = manifest?.Manifest?.Where(x => x?.Key == bundle).ToArray();
            if (matches is not { Length: 1 })
                return "В bundles.json должна быть одна запись с ключом " + bundle;
            if (matches[0].DependencyKeys?.Contains(dependency) != true)
                return "В bundles.json отсутствует зависимость " + dependency;
            if (!File.Exists(modelFile)) return "Нет файла " + modelFile;
            using var stream = new FileStream(modelFile, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length < 64 || !await new SPTarkov.Server.Core.Utils.FileUtil()
                .VerifyBundleHeaderAsync(stream, ct).ConfigureAwait(false))
                return "Повреждён заголовок модели " + modelFile;
            // UnityFS хранит полный размер пакета в big-endian после двух строк версии.
            stream.Position = 0;
            byte[] header = new byte[64];
            await stream.ReadExactlyAsync(header.AsMemory(), ct).ConfigureAwait(false);
            if (!header.AsSpan(0, 8).SequenceEqual("UnityFS\0"u8))
                return "Неверный формат UnityFS в " + modelFile;
            int first = System.Array.IndexOf(header, (byte)0, 12);
            int last = first < 0 ? -1 : System.Array.IndexOf(header, (byte)0, first + 1);
            if (last < 0 || last + 9 > header.Length ||
                System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(header.AsSpan(last + 1, 8)) != stream.Length)
                return "Размер файла модели не совпадает с заголовком UnityFS. Проверьте " + modelFile;
            return null;
        }
        catch (JsonException ex) { return "Ошибка в bundles.json. " + ex.Message; }
        catch (IOException ex) { return "Не удалось прочитать файлы модели. " + ex.Message; }
        catch (System.UnauthorizedAccessException ex) { return "Нет доступа к файлам модели. " + ex.Message; }
    }

    public const string Rsa = "66ffc246a81a4f85e70d4d06";
    public const string Mpx = "58948c8e86f77409493f7266";
    public const string UziAdapter = "668672b8c99550c6fd0f0b29";
    public const string RailSlotId = "6944d10f51a63ba8cc190002";
    public static readonly StockModel Rail = new(
        "6944d10f51a63ba8cc190001", "dm_mp5k_picatinny", "MP5K 1913", "6944d10f51a63ba8cc19001",
        Cards.Adapter);

    private static Slot? NativeSlot(Dictionary<MongoId, TemplateItem> items, string tpl, string slotName=Stock)
    {
        if (!items.TryGetValue(tpl,out var item)) return null;
        var slots = item.Properties?.Slots?.Where(x=>x.Name==slotName).ToArray();
        return slots is {Length:1} ? slots[0] : null;
    }
    // Copy only specific native templates. Never propagate another mod's wildcard or a loop.
    private static readonly string[] Native1913 = {
        "58ac1bf086f77420ed183f9f", "5894a13e86f7742405482982",
        "5fbcc429900b1d5091531dd7", "5fbcc437d724d907e2077d5c",
        "5c5db6ee2e221600113fba54", "5c5db6f82e2216003a0fe914", "6529348224cbe3c74a05e5c4",
        "68badb6458dbe419740b1520", "68d566f3f3d7cd248f0a06db"
    };
    private string? RegisterRail()
    {
        var items = templates.Items;
        if (items.ContainsKey(Rail.Id)) return "Конфликт ID.";
        if (ReadFilter(NativeSlot(items,Receiver))?.Filter?.Contains(Cap)!=true)
            return "Не найден слот приклада MP5K.";
        var slot = NativeSlot(items,Rsa);
        if (slot==null || ReadFilter(slot) is not { } source) return "Нет слота RSA-SCAR 1913.";
        var ids=Native1913.Select(x=>new MongoId(x)).Where(x=>source.Filter!.Contains(x)).ToHashSet();
        var mpx=ReadFilter(NativeSlot(items,Mpx))?.Filter;
        var uzi=ReadFilter(NativeSlot(items,UziAdapter,"mod_stock_000"))?.Filter;
        foreach (string brace in new[]{"6686717ffb75ee4a5e02eb19","6761496fe2cf1419500357e9"})
            if (mpx?.Contains(brace)==true && uzi?.Contains(brace)==true) ids.Add(new MongoId(brace));
        ids.RemoveWhere(x=>!items.TryGetValue(x,out var child) || child.Properties==null ||
            child.Parent.ToString()!="55818a594bdc2db9688b456a" ||
            child.Properties.ConflictingItems?.Contains(Receiver)==true ||
            child.Properties.ConflictingItems?.Contains(Rail.Id)==true ||
            items[Receiver].Properties?.ConflictingItems?.Contains(x)==true);
        if (ids.Count==0) return "Не найдены совместимые приклады.";
        var nested = ReplaceFilter(slot,source,ids) with {
            Id=new MongoId(RailSlotId), Parent=new MongoId(Rail.Id), Required=false
        };
        var details=new NewItemFromCloneDetails {
            ItemTplToClone = Rsa, ParentId = "55818a594bdc2db9688b456a",
            NewId=Rail.Id, NewItemName=Rail.PartName, AddToHandbook=true,
            HandbookParentId="5b5f757486f774093e6cb507", HandbookPriceRoubles=8000,
            AddToFleaPriceDb=true, FleaPriceRoubles=8000, AddToWeaponShelf=false,
            Locales=new() {
                ["en"]=new LocaleDetails { Name=Rail.NameEn, ShortName=Rail.Card.Short, Description=Rail.TextEn },
                ["ru"]=new LocaleDetails { Name=Rail.NameRu, ShortName=Rail.Card.Short, Description=Rail.TextRu }
            },
            OverrideProperties=new TemplateItemProperties {
                Name=Rail.PartName, ShortName=Rail.Card.Short, Description=Rail.TextEn,
                Recoil=0, Ergonomics=0, Foldable=false, Weight=0.12, Slots=new[]{nested},
                Prefab=new Prefab { Path=Rail.Bundle, Rcid="" }
            }
        };
        var result=customItems.CreateItemFromClone(details,typeof(Plugin).Assembly);
        if (!result.Success) return string.Join(", ", result.Errors);
        if (ReadFilter(NativeSlot(items,Rail.Id))?.Filter?.SetEquals(ids)!=true ||
            !AttachStock(items,Rail)) return "Ошибка подключения слота.";
        logger.Info($"[MP5 Enhanced] MP5K 1913: {ids.Count} совместимых модулей.");
        return null;
    }

    private string? RegisterStock(StockModel spec)
    {
        var items = templates.Items;
        if (items.ContainsKey(spec.Id)) return "Конфликт ID приклада.";
        if (!items.ContainsKey(Donor)) return "Нет исходного шаблона.";
        var result = customItems.CreateItemFromClone(StockDetails(spec), typeof(Plugin).Assembly);
        if (!result.Success) return string.Join(", ", result.Errors);
        return AttachStock(items, spec) ? null : "Не удалось подключить приклад к слоту MP5K.";
    }

    public static bool Matches(Dictionary<MongoId,TemplateItem> items, StockModel spec) =>
        items.TryGetValue(spec.Id, out var item) && item.Name == spec.PartName &&
        item.Properties?.Prefab?.Path == spec.Bundle;

    public static bool AttachStock(Dictionary<MongoId,TemplateItem> items, StockModel spec)
    {
        if (!Matches(items, spec) ||
            !items.TryGetValue(Receiver, out var kurtz) || kurtz.Properties?.Slots is not { } current)
            return false;
        var slots = current.ToList();
        int i = slots.FindIndex(s => s.Name == Stock);
        if (i < 0 || slots.Count(s => s.Name == Stock) != 1 ||
            ReadFilter(slots[i]) is not { } filter || !filter.Filter!.Contains(Cap)) return false;
        slots[i] = ReplaceFilter(slots[i], filter, filter.Filter!.Append(new MongoId(spec.Id)).ToHashSet());
        kurtz.Properties.Slots = slots;
        return true;
    }
}

[Injectable(InjectionType.Singleton, OnLoadOrder.TraderRegistration + 1)]
public sealed class Offers(TemplateTable templates, TradersTable traders, ISptLogger<Offers> logger) : IOnLoad
{
    private const string Peacekeeper = "5935c25fb3acc3127c3d8cd9";
    private const string Dollars = "5696686a4bdc2da3298b456a";
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var assort=traders.GetTrader(Peacekeeper)?.Assort;
        if (assort==null) { logger.Warning("[MP5 Enhanced] Нет ассортимента Миротворца."); return Task.CompletedTask; }
        foreach (var spec in Plugin.Models.Append(Plugin.Rail))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Plugin.Matches(templates.Items,spec)) continue;
            if (Add(templates.Items,assort,spec)) logger.Info($"[MP5 Enhanced] Миротворец LL2: {spec.Label}.");
            else logger.Warning($"[MP5 Enhanced] Предложение {spec.Label} пропущено.");
        }
        if(templates.Items.TryGetValue(Plugin.Utg,out var utg) && utg.Name==Plugin.UtgName &&
           utg.Properties?.Prefab?.Path==Plugin.UtgKey && utg.Properties.Slots?.Count()==7 &&
           AddPart(templates.Items,assort,Plugin.Utg,Plugin.UtgOffer,168))
            logger.Info("[MP5 Enhanced] Миротворец LL2: UTG PRO Extended.");
        if(templates.Items.TryGetValue(Plugin.SureGuard,out var sf) && sf.Properties?.Prefab?.Path==Plugin.SureKey &&
           sf.Name=="dm_mp5_sf328lmf" && sf.Properties.Slots?.Any()!=true &&
           AddPart(templates.Items,assort,Plugin.SureGuard,Plugin.SureOffer,152))
            logger.Info("[MP5 Enhanced] Миротворец LL2: SureFire 328LMF со встроенным фонарём.");
        if (templates.Items.TryGetValue(Plugin.Mag,out var mag) && mag.Name=="dm_mp5_hkp40" &&
            mag.Properties?.Prefab?.Path==Plugin.MagKey && mag.Properties.Cartridges?.SingleOrDefault()?.MaxCount==40 &&
            AddPart(templates.Items,assort,Plugin.Mag,Plugin.MagOffer,54))
            logger.Info("[MP5 Enhanced] Миротворец LL2: HKP-40.");
        if (templates.Items.TryGetValue(Plugin.Micro,out var micro) && micro.Name=="dm_mp5k_micro" &&
            micro.Properties?.Prefab?.Path==Plugin.MicroKey && AddPart(templates.Items,assort,Plugin.Micro,Plugin.MicroOffer,48))
            logger.Info("[MP5 Enhanced] Миротворец LL2: K-Micro.");
        foreach (var spec in Plugin.Handguards.Append(Plugin.SdGuard))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!templates.Items.TryGetValue(spec.Id,out var guard) || guard.Name!=spec.Name ||
                guard.Properties?.Prefab?.Path!=spec.Bundle) continue;
            if (AddPart(templates.Items,assort,spec.Id,spec.Offer,spec.Usd))
                logger.Info($"[MP5 Enhanced] Миротворец LL2: цевьё {spec.Label}.");
            else logger.Warning($"[MP5 Enhanced] Предложение {spec.Label} пропущено.");
        }
        return Task.CompletedTask;
    }
    public const string GuardOffer = "6944d10f51a63ba8cc150010";
    public static bool Add(Dictionary<MongoId,TemplateItem> items, TraderAssort assort, Plugin.StockModel spec) =>
        Plugin.Matches(items,spec) && AddPart(items,assort,spec.Id,spec.Offer(0),spec==Plugin.Rail ? 64 : 128);

    // Only standalone parts. Keep the old loose offer IDs and do not emit kit IDs 1..8.
    private static bool AddPart(Dictionary<MongoId,TemplateItem> items, TraderAssort assort,
        string tpl, string offer, int price)
    {
        if (!items.ContainsKey(Dollars) || !items.ContainsKey(tpl) ||
            assort.Items==null || assort.BarterScheme==null || assort.LoyalLevelItems==null ||
            assort.Items.Any(i=>i.Id.ToString()==offer) || assort.BarterScheme.ContainsKey(offer) ||
            assort.LoyalLevelItems.ContainsKey(offer)) return false;
        assort.Items.Add(new Item { Id=offer, Template=tpl, ParentId="hideout", SlotId="hideout",
            Upd=new Upd { UnlimitedCount=true, StackObjectsCount=999999 } });
        assort.LoyalLevelItems[offer]=2;
        assort.BarterScheme[offer]=new(){new(){new BarterScheme { Template=Dollars, Count=price }}};
        return true;
    }
}
