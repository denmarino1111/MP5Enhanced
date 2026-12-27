using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Denmarino.MP5K.Server;

// Inventory text is distinct from persistent IDs, prefab keys and diagnostic labels.
public sealed record ItemCard(string Short, string Ru, string DescriptionRu, string En, string DescriptionEn)
{
    public LocaleDetails English() => new() { Name=En, ShortName=Short, Description=DescriptionEn };
    public LocaleDetails Russian() => new() { Name=Ru, ShortName=Short, Description=DescriptionRu };
}

public static class Cards
{
    public static readonly ItemCard Sd = new(
        "SD Tri-Rail",
        "Цевьё B&T Tri-Rail для HK MP5SD",
        "Алюминиевое цевьё для пистолета-пулемёта HK MP5SD производства швейцарской компании Brügger & Thomet. Оснащено двумя боковыми планками Пикатинни для установки тактических устройств и нижней планкой для передней рукоятки.",
        "HK MP5SD B&T Tri-Rail handguard",
        "An aluminum handguard for the HK MP5SD submachine gun. Features two side Picatinny rails for tactical devices and a lower rail for a foregrip. Manufactured by Brügger & Thomet, Switzerland.");
    public static readonly ItemCard Sure = new(
        "328LMF",
        "Цевьё SureFire 328LMF со встроенным фонарём для HK MP5",
        "Полимерное цевьё со встроенным светодиодным фонарём для пистолета-пулемёта HK MP5. На правой стороне цевья расположена нажимная панель, на левой — переключатель постоянного света. Производство SureFire.",
        "HK MP5 SureFire 328LMF handguard with integral flashlight",
        "A polymer handguard with an integral LED flashlight for the HK MP5 submachine gun. Features a pressure pad on the right and a constant-on switch on the left. Manufactured by SureFire.");
    public static readonly ItemCard Magazine = new(
        "HKP-40",
        "Магазин прямой HKP на 40 патронов 9x19 для HK MP5",
        "Стальной магазин на 40 патронов 9x19 мм для пистолетов-пулемётов HK MP5, MP5SD и MP5K. Разработан компанией HK Parts на основе ранних прямых магазинов MP5. Оснащён стальным подавателем и ограничителем глубины установки.",
        "HK MP5 9x19 HKP 40-round straight magazine",
        "A 40-round steel magazine for the HK MP5, MP5SD and MP5K submachine guns, chambered in 9x19mm. Based on the early straight MP5 magazines, the HK Parts design features a steel follower and an over-insertion stop.");

    public static readonly ItemCard Classic = new(
        "MP5K HK",
        "Приклад складной Heckler & Koch для HK MP5K",
        "Штатный рамочный приклад пистолета-пулемёта HK MP5K-PDW. Производство Heckler & Koch.",
        "HK MP5K Heckler & Koch folding stock",
        "The standard folding stock of the HK MP5K-PDW submachine gun. Manufactured by Heckler & Koch.");

    public static readonly ItemCard BtStock = new(
        "MP5K B&T",
        "Приклад складной B&T BT-20151-2-US для HK MP5K",
        "Складной рамочный приклад для пистолета-пулемёта HK MP5K и его гражданских версий SP5K и SP89. Изготовлен из полимера и оснащён поворотной антабкой. Производство Brügger & Thomet, Швейцария.",
        "HK MP5K B&T BT-20151-2-US folding stock",
        "A folding polymer stock for the HK MP5K submachine gun and its civilian SP5K and SP89 variants. Equipped with a sling swivel. Manufactured by Brügger & Thomet, Switzerland.");

    public static readonly ItemCard Bt = new(
        "B&T 3x NAR",
        "Цевьё алюминиевое B&T 3x NAR для HK MP5K",
        "Алюминиевое цевьё BT-21573 производства Brügger & Thomet для пистолета-пулемёта HK MP5K. Оснащено тремя направляющими стандарта NAR для установки передней рукоятки и тактических устройств.",
        "HK MP5K B&T 3x NAR aluminum handguard",
        "The BT-21573 aluminum handguard for the HK MP5K submachine gun, manufactured by Brügger & Thomet. Features three NATO accessory rails for mounting a foregrip and tactical devices.");

    public static readonly ItemCard Midwest = new(
        "MI SP89M",
        "Цевьё Midwest Industries MI-SP89M M-LOK для HK MP5K",
        "Алюминиевое цевьё производства Midwest Industries для пистолета-пулемёта HK MP5K. В нижней и боковых частях цевья выполнены пазы M-LOK для крепления дополнительного оборудования.",
        "HK MP5K Midwest Industries MI-SP89M M-LOK handguard",
        "An aluminum handguard for the HK MP5K submachine gun, manufactured by Midwest Industries. Features M-LOK slots on the sides and underside for mounting accessories.");

    public static readonly ItemCard Grip = new(
        "HKP VFG",
        "Цевьё HKP VFG M-LOK с вертикальной рукояткой для HK MP5K",
        "Полимерное цевьё со встроенной вертикальной рукояткой и передним упором для HK MP5K. С обеих сторон расположены пазы M-LOK для установки направляющих. Производство HK Parts.",
        "HK MP5K HKP VFG M-LOK handguard with vertical foregrip",
        "A polymer handguard with an integral vertical foregrip and hand stop for the HK MP5K. Features an M-LOK slot on each side for mounting rail sections. Manufactured by HK Parts.");

    public static readonly ItemCard Adapter = new(
        "MP5K PIC",
        "Переходник под приклады стандарта Пикатинни для HK MP5K",
        "Переходник для пистолета-пулемёта HK MP5K. Устанавливается вместо штатной задней крышки ствольной коробки и позволяет использовать приклады с креплением стандарта MIL-STD-1913.",
        "HK MP5K Stock Picatinny adapter",
        "A rear adapter for the HK MP5K submachine gun. Replaces the standard receiver end cap and allows the use of stocks with a Picatinny interface.");

    public static readonly ItemCard Micro = new(
        "MP5K Micro",
        "Крепление низкопрофильное под коллиматорные прицелы для HK MP5K",
        "Низкопрофильное крепление с короткой направляющей Пикатинни для установки компактных коллиматорных прицелов на ствольную коробку HK MP5K.",
        "HK MP5K low-profile Picatinny reflex sight mount",
        "A low-profile receiver mount for the HK MP5K submachine gun. Features a short Picatinny rail for compact reflex sights.");
}
