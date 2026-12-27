using System.Collections.Generic;
using System.Linq;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace Denmarino.MP5K.Server;

public sealed partial class Plugin
{
    public const string Utg = "6944d10f51a63ba8cc260001";
    public const string UtgOffer = "6944d10f51a63ba8cc260010";
    public const string UtgKey = "dm_mp5_utg_ext.bundle";
    public const string UtgName = "dm_mp5_utg_ext";
    public const string LongMount = "5a966ec8a2750c00171b3f36";
    private static readonly ItemCard UtgCard = new(
        "UTG PRO Ext",
        "Цевьё UTG PRO Extended M-LOK для HK MP5 (чёрное)",
        "Удлинённое алюминиевое цевьё UTG PRO MTU055SSME для пистолета-пулемёта HK MP5. Верхняя планка Пикатинни проходит над ствольной коробкой и заменяет отдельный кронштейн для прицела. Перед мушкой расположены три короткие планки для тактических устройств. Предусмотрены пазы M-LOK. Производство Leapers.",
        "HK MP5 UTG PRO Extended M-LOK handguard (Black)",
        "The UTG PRO MTU055SSME aluminum handguard for the HK MP5 features an integrated top rail for optics, M-LOK slots and three short Picatinny rails extending beyond the front sight. Manufactured by Leapers.");
    private string? RegisterUtg()
    {
        var items=templates.Items;
        var socket=NativeSlot(items,FullReceiver,GuardSlot);
        if (items.ContainsKey(Utg) || socket==null || ReadFilter(socket) is not {} filter ||
            !filter.Filter!.Contains(GuardDonor) || !items.TryGetValue(GuardDonor,out var donor) ||
            donor.Properties?.Prefab?.Path!=GuardDependency) return "Проверьте ID и слот цевья MP5.";
        var specs=new[] {
            (Mfi,"mod_scope","mod_scope"),
            (MiDonor,"mod_mount_000","mod_mount_000"),
            (MiDonor,"mod_mount_001","mod_mount_001"),
            (MiDonor,"mod_foregrip","mod_foregrip"),
            (GuardDonor,"mod_tactical_000","mod_tactical_000"),
            (GuardDonor,"mod_tactical_001","mod_tactical_001"),
            (GuardDonor,"mod_tactical_000","mod_tactical_002")
        };
        var slots=new List<Slot>();
        foreach(var (parent,source,name) in specs)
        {
            var slot=NativeSlot(items,parent,source);
            if(slot==null || ReadFilter(slot) is not {} f) return "Нет штатного слота "+source;
            var choices=f.Filter!.Where(items.ContainsKey).ToHashSet();
            if(choices.Count==0) return "Пустой фильтр "+source;
            slots.Add(ReplaceFilter(slot,f,choices) with {
                Name=name, Required=false, Parent=new MongoId(Utg),
                Id=new MongoId(Utg[..^1]+(slots.Count+2))
            });
        }
        var blocked=new HashSet<MongoId>{Mfi,LongMount};
        var result=customItems.CreateItemFromClone(new NewItemFromCloneDetails {
            ItemTplToClone=GuardDonor,ParentId="55818a104bdc2db9688b4569",NewId=Utg,
            NewItemName=UtgName,AddToHandbook=true,HandbookParentId="5b5f75e486f77447ec5d7712",
            HandbookPriceRoubles=21000,AddToFleaPriceDb=true,FleaPriceRoubles=21000,AddToWeaponShelf=false,
            Locales=new(){["en"]=UtgCard.English(),["ru"]=UtgCard.Russian()},
            OverrideProperties=new TemplateItemProperties {
                Name=UtgName,ShortName=UtgCard.Short,Description=UtgCard.DescriptionEn,
                Weight=.298,Ergonomics=7,Recoil=-2,Width=3,Height=1,Slots=slots,
                ConflictingItems=blocked, Prefab=new Prefab{Path=UtgKey,Rcid=""}
            }
        },typeof(Plugin).Assembly);
        if(!result.Success) return string.Join(", ",result.Errors);
        var props=items[FullReceiver].Properties!;
        var include=ReplaceFilter(socket,filter,filter.Filter!.Append(new MongoId(Utg)).ToHashSet());
        props.Slots=props.Slots!.Select(s=>s.Name==GuardSlot?include:s).ToArray();
        return null;
    }
}
