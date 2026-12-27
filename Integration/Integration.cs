using System;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Services.Items;
using SPTarkov.Server.Core.Services.Modding;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Utils.Json;
using SPTarkov.Server.Core.Utils.Json.Converters;
using SPTarkov.Server.Core.Utils.Cloners;
using Denmarino.MP5K.Server;

public class TestLogger : DispatchProxy {
    protected override object Invoke(MethodInfo m,object[] args) {
        if(m.ReturnType==typeof(bool)) return false;
        Console.WriteLine(m.Name+" "+args[0]);
        return null;
    }
    public static ISptLogger<T> For<T>() => Create<ISptLogger<T>,TestLogger>();
}
public sealed class LocalCloner(JsonSerializerOptions opts) : ICloner {
    public T Clone<T>(T item) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(item,opts),opts);
}
class Integration {
 static void Assert(bool yes,string name){
   if(!yes) throw new Exception(name);
   Console.WriteLine("OK "+name);
 }
 static void Main(string[] args){
   var dir=args[0]+"/";
   var options=new JsonSerializerOptions {DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull,
     Converters={new ListOrTConverter<int>(),new FloatOrIrregularFloatArrayConverter(),new StringToMongoIdConverter(),new JsonStringEnumConverter()}};
   var db=new TemplateTable {Character=default,MainQuestNotes=default,MainQuests=default,QuestChains=default,VariableGroups=default,QuestVariables=default,SubtitleTracks=default,Tapes=default,Endings=default,LeagueRanks=default,CustomisationStorage=default,Prestige=default,Quests=default,RepeatableQuests=default,Customization=default,Dialogue=default,Profiles=default,Prices=JsonSerializer.Deserialize<Dictionary<MongoId,double>>(File.ReadAllText(dir+"templates/prices.json"),options),DefaultEquipmentPresets=default,Achievements=default,CustomAchievements=default,LocationServices=default,Items=new(), Handbook=JsonSerializer.Deserialize<HandbookBase>(File.ReadAllText(dir+"templates/handbook.json"),options)};
   var root=JsonDocument.Parse(File.ReadAllBytes(dir+"templates/items.json")).RootElement;
   const string upper="5d2f261548f03576f500e7b7", donor="5926d40686f7740f152b6b7e",pk="5935c25fb3acc3127c3d8cd9";
   foreach(var id in new[]{upper,donor,Plugin.SdReceiver,Plugin.SdOriginal,"59c63b4486f7747afb151c1c","5926d33d86f77410de68ebc0",Plugin.Mp5Gun,Plugin.Mfi,Plugin.Rsa,Plugin.Mpx,Plugin.UziAdapter,Plugin.MiDonor,Plugin.GuardDonor,"5d2f0d8048f0356c925bc3b0","5926c0df86f77462f647f764","5926d3c686f77410de68ebc8","5d2f25bc48f03502573e5d85","5c0000c00db834001a6697fc","5926c3b286f774640d189b6b","5926d2be86f774134d668e4e","5926e16e86f7742f5a0f7ecb","5d2f259b48f0355a844acd74","5d2f2d5748f03572ec0c0139","5696686a4bdc2da3298b456a"})
      db.Items[id]=JsonSerializer.Deserialize<TemplateItem>(root.GetProperty(id).GetRawText(),options);
   var sdUpper=db.Items[Plugin.SdReceiver].Properties;
   var sdSlot=sdUpper.Slots.Single(x=>x.Name=="mod_handguard");
   var sdBefore=sdSlot.Properties.Filters.Single().Filter.ToHashSet();
   string OtherSdSlots()=>JsonSerializer.Serialize(sdUpper.Slots.Where(s=>s.Name!="mod_handguard"),options);
   string SdParts()=>JsonSerializer.Serialize(new[]{Plugin.SdOriginal,"59c63b4486f7747afb151c1c","5926d33d86f77410de68ebc0"}.Select(k=>db.Items[k]),options);
   var sdSnapshot=OtherSdSlots();
   var untouched=SdParts();
   var mp5Slot=db.Items[Plugin.FullReceiver].Properties.Slots.Single(x=>x.Name=="mod_handguard");
   var originalGuards=mp5Slot.Properties.Filters.Single().Filter.ToHashSet();
   var magOriginal=db.Items[Plugin.Mag30].Properties;
   var magSnapshot=JsonSerializer.Serialize(magOriginal,options);
   var hosts=new[]{Plugin.Mp5Gun,Plugin.KurtzGun};
   var originalFilters=hosts.ToDictionary(id=>id,id=>db.Items[id].Properties.Slots.Single(x=>x.Name=="mod_magazine").Properties.Filters.Single().Filter.ToHashSet());
   var rsaSource=db.Items[Plugin.Rsa].Properties;
   var snapshot=JsonSerializer.Serialize(rsaSource,options);
   var mpxStock=db.Items[Plugin.Mpx].Properties.Slots.Single(x=>x.Name=="mod_stock").Properties.Filters.Single().Filter;
   foreach(var k in mpxStock.Union(rsaSource.Slots.Single(x=>x.Name=="mod_stock").Properties.Filters.Single().Filter)) db.Items[k]=JsonSerializer.Deserialize<TemplateItem>(root.GetProperty(k.ToString()).GetRawText(),options);
   var mfiProps=db.Items[Plugin.Mfi].Properties;
   var mfiOrig=JsonSerializer.Serialize(mfiProps,options);
   var gripOrig=JsonSerializer.Serialize(db.Items[Plugin.GuardOriginal].Properties,options);
   foreach(var k in mfiProps.Slots.Single(x=>x.Name=="mod_scope").Properties.Filters.Single().Filter)
      db.Items[k]=JsonSerializer.Deserialize<TemplateItem>(root.GetProperty(k.ToString()).GetRawText(),options);
   var bt=db.Items[Plugin.GuardDonor].Properties;
   var mlok=db.Items[Plugin.MiDonor].Properties;
   var miSnapshot=JsonSerializer.Serialize(mlok,options);
   string before=JsonSerializer.Serialize(bt,options);
   foreach(var entry in bt.Slots.Concat(mlok.Slots).SelectMany(s=>s.Properties.Filters.Single().Filter).Distinct()){
      var tpl=entry.ToString();
      db.Items[tpl]=JsonSerializer.Deserialize<TemplateItem>(root.GetProperty(tpl).GetRawText(),options);
   }
   var locales=new LocaleTable {Languages=new(){["ru"]="Russian",["en"]="English"},Global=new(),Menu=new()};
   foreach(var lang in locales.Languages.Keys) locales.Global[lang]=new LazyLoad<GlobalLocaleDictionary>(()=>new GlobalLocaleDictionary(), true);
   var asm=typeof(Plugin).Assembly;
   var metadata=new Metadata();
   var mod=new SptMod {Assemblies=new[]{asm},ModMetadata=metadata,Directory=System.IO.Path.GetDirectoryName(asm.Location)};
   var cache=new ModItemCacheService(TestLogger.For<ModItemCacheService>(),new[]{mod});
   var classes=new ItemBaseClassService(TestLogger.For<ItemBaseClassService>(),db,null);
   var custom=new CustomItemService(TestLogger.For<CustomItemService>(),db,locales,null,null,null,classes,cache,new LocalCloner(options));
   var seller=JsonSerializer.Deserialize<TraderAssort>(File.ReadAllText(dir+"traders/"+pk+"/assort.json"),options);
   var traders=new TradersTable { [pk]=new Trader{Base=default,Dialogue=default,QuestAssort=default,Assort=seller} };
   int original=seller.Items.Count;
   int barters=seller.BarterScheme.Count,levels=seller.LoyalLevelItems.Count;
   var originalItems=JsonSerializer.Serialize(seller.Items,options);
   var plugin=new Plugin(db,custom,TestLogger.For<Plugin>());
   var offers=new Offers(db,traders,TestLogger.For<Offers>());
   plugin.OnLoadAsync(default).GetAwaiter().GetResult();
   offers.OnLoadAsync(default).GetAwaiter().GetResult();
   var expected = Plugin.Models.Where(x=>args.Length==1 || (args[1]!=x.Label && args[1]!="both")).ToArray();
   bool guardExpected=args.Length==1 || (args[1]!="BT-21573" && args[1]!="both");
   bool miExpected=args.Length==1 || (args[1]!="MI-SP89M" && args[1]!="both");
   bool gripExpected=args.Length==1 || (args[1]!="K-MLOK" && args[1]!="both");
   bool microExpected=args.Length==1 || (args[1]!="K-Micro" && args[1]!="both");
   string guard=Plugin.TriRail;
   var hg=db.Items[upper].Properties.Slots.Single(x=>x.Name=="mod_handguard");
   var supported=hg.Properties.Filters.Single().Filter;
   Assert(hg.Required==true && supported.Contains(Plugin.GuardOriginal) && supported.Count==1+(guardExpected?1:0)+(miExpected?1:0)+(gripExpected?1:0),"Factory grip and mandatory slot preserved");
   Assert(before==JsonSerializer.Serialize(bt,options),"Native TL99 unchanged");
   Assert(!root.TryGetProperty(guard,out _) && metadata.Version.ToString()=="2.0.2","Unique ID and version");
   if(guardExpected){
      var props=db.Items[guard].Properties;
      Assert(supported.Contains(guard) && props.Prefab.Path==Plugin.GuardKey && props.Slots.Count()==3,"BT-21573 loaded with three slots");
      Assert(db.Handbook.Items.Single(x=>x.Id.ToString()==guard).Price==12000 && db.Prices[guard]==12000,"Tri-Rail prices");
      Assert(props.Weight==0.162 && props.Ergonomics==8 && props.Recoil==-1,"Tri-Rail stats");
      foreach(var lang in locales.Languages.Keys) Assert(locales.Global[lang].Value[guard+" ShortName"]==Cards.Bt.Short,"BT locale "+lang);
      foreach(var slot in props.Slots){
         var source=bt.Slots.Single(x=>x.Name==slot.Name);
         var targets=slot.Properties.Filters.Single().Filter;
         var wanted=source.Properties.Filters.Single().Filter.ToHashSet();
         if(slot.Name=="mod_foregrip"){
            var exclusions=new[]{"59f8a37386f7747af3328f06","588226d124597767ad33f787","588226dd24597767ad33f789",
                "588226e62459776e3e094af7","588226ef24597767af46e39c","5b057b4f5acfc4771e1bd3e9","5f6340d3ca442212f4047eb2",
                "5c1bc5af2e221602b412949b","655df24fdf80b12750626d0a"};
            Assert(exclusions.All(id=>wanted.Remove(id) && !targets.Contains(id)),"BT excludes 9 long grips");
            var devices=bt.Slots.Single(x=>x.Name=="mod_tactical_000").Properties.Filters.Single().Filter;
            Assert(wanted.Count==32 && devices.Count==24 && devices.All(id=>targets.Contains(id)),"BT 32 grips + 24 tactical devices and mounts");
            wanted.UnionWith(devices);
         }
         Assert(slot.Id!=source.Id && slot.Parent.ToString()==guard && slot.Required==false &&
           targets.SetEquals(wanted),slot.Name+" "+targets.Count);
      }
      var loose=seller.Items.Single(i=>i.Id.ToString()==Offers.GuardOffer);
      var cost=seller.BarterScheme[loose.Id].Single().Single();
      Assert(loose.Template.ToString()==guard && loose.ParentId=="hideout" && seller.LoyalLevelItems[loose.Id]==2 &&
         cost.Count==96 && cost.Template.ToString()=="5696686a4bdc2da3298b456a","Guard LL2 USD 96");
   } else Assert(!db.Items.ContainsKey(guard) && !supported.Contains(guard) && !seller.Items.Any(i=>i.Id.ToString()==Offers.GuardOffer),"No item or trade for BT-21573");
   const string mi=Plugin.Midwest;
   Assert(miSnapshot==JsonSerializer.Serialize(mlok,options),"Native Midwest MPX unchanged");
   Assert(!root.TryGetProperty(mi,out _) && !db.Items["5926c0df86f77462f647f764"].Properties.Slots.Single(s=>s.Name=="mod_handguard").Properties.Filters.Single().Filter.Contains(mi),"MP5K only");
   if(miExpected){
      var props=db.Items[mi].Properties;
      Assert(supported.Contains(mi) && props.Prefab.Path==Plugin.MiKey && props.Slots.Count()==3,"MI-SP89M registered");
      Assert(props.Weight==0.074 && props.Ergonomics==9 && props.Recoil==0,"MI gameplay stats");
      Assert(db.Handbook.Items.Single(x=>x.Id.ToString()==mi).Price==11000 && db.Prices[mi]==11000,"MI prices");
      foreach(var lang in locales.Languages.Keys) Assert(locales.Global[lang].Value[mi+" ShortName"]==Cards.Midwest.Short,"MI locale "+lang);
      string[] grips={"665d5d9e338229cfd6078da1","665edce564fb556f940ab32a","651a8bf3a8520e48047bf708","651a8e529829226ceb67c319"};
      foreach(var name in new[]{"mod_foregrip","mod_mount_000","mod_mount_001"}){
         var slot=props.Slots.Single(s=>s.Name==name);
         var valid=name=="mod_foregrip"?grips:new[]{Plugin.MiniRail};
         Assert(slot.Parent.ToString()==mi && slot.Required==false &&
            slot.Properties.Filters.Single().Filter.SetEquals(valid.Select(x=>new MongoId(x))),"MI "+name);
      }
      var loose=seller.Items.Single(i=>i.Id.ToString()==Plugin.MiOffer);
      var cost=seller.BarterScheme[loose.Id].Single().Single();
      Assert(loose.Template.ToString()==mi && loose.ParentId=="hideout" && seller.LoyalLevelItems[loose.Id]==2 &&
         cost.Count==88 && cost.Template.ToString()=="5696686a4bdc2da3298b456a","MI LL2 USD 88");
   } else Assert(!db.Items.ContainsKey(mi) && !supported.Contains(mi) && !seller.Items.Any(i=>i.Id.ToString()==Plugin.MiOffer),"No item or trade for MI-SP89M");
   var allowed = db.Items[upper].Properties.Slots.Single(s=>s.Name=="mod_stock").Properties.Filters.Single().Filter;
   Assert(allowed.Contains(donor) && allowed.Contains("5926d3c686f77410de68ebc8") && allowed.Contains("5d2f25bc48f03502573e5d85"),"Native A3, A2 and End Cap");
   const string retiredId="6944d10f51a63ba8cc120001";
   Assert(!allowed.Contains(retiredId) && !db.Items.ContainsKey(retiredId) && !db.Prices.ContainsKey(retiredId) &&
          !db.Handbook.Items.Any(x=>x.Id.ToString()==retiredId) && !seller.Items.Any(x=>x.Template.ToString()==retiredId) &&
          !seller.BarterScheme.ContainsKey("6944d10f51a63ba8cc120010") && !seller.LoyalLevelItems.ContainsKey("6944d10f51a63ba8cc120010"),"No K-PDW template, slot, handbook, price or offer");
   const string removedId="6944d10f51a63ba8cc180001";
   Assert(!allowed.Contains(removedId) && !db.Items.ContainsKey(removedId) && !db.Prices.ContainsKey(removedId) &&
          !db.Handbook.Items.Any(x=>x.Id.ToString()==removedId) && !seller.Items.Any(x=>x.Template.ToString()==removedId) &&
          !seller.BarterScheme.ContainsKey("6944d10f51a63ba8cc180010") && !seller.LoyalLevelItems.ContainsKey("6944d10f51a63ba8cc180010"),"No retired stock template, slot, handbook, price or offer");
   var adapter=Plugin.Rail;
   bool railExpected=args.Length==1 || (args[1]!=adapter.Label && args[1]!="both");
   Assert(snapshot==JsonSerializer.Serialize(rsaSource,options),"RSA-SCAR template not modified");
   Assert(allowed.Count==3+expected.Length+(railExpected?1:0),"Receiver filter size");
   if(railExpected){
     var rail=db.Items[adapter.Id];
     var nested=rail.Properties.Slots.Single();
     var fit=nested.Properties.Filters.Single().Filter;
     Assert(allowed.Contains(adapter.Id) && nested.Parent.ToString()==adapter.Id &&
       nested.Id.ToString()==Plugin.RailSlotId && nested.Name=="mod_stock" && nested.Required==false,"MP5K / 1913 / optional stock");
     Assert(fit.Count==11 && fit.SetEquals(mpxStock.Append(new MongoId("68d566f3f3d7cd248f0a06db"))) && !allowed.Overlaps(fit) && !fit.Contains(adapter.Id),"11 original templates and no loops or direct fitting");
     Assert(!db.Items["5926c0df86f77462f647f764"].Properties.Slots.Single(x=>x.Name=="mod_stock").Properties.Filters.Single().Filter.Contains(adapter.Id),"MP5 unaffected");
     Assert(rail.Properties.Prefab.Path==adapter.Bundle && rail.Properties.Recoil==0 && rail.Properties.Ergonomics==0 && rail.Properties.Weight==0.12,"Adapter prefab and stats");
     foreach(var lang in locales.Languages.Keys) Assert(locales.Global[lang].Value[adapter.Id+" Name"]==(lang=="ru"?adapter.NameRu:adapter.NameEn),"Rail locale "+lang);
     foreach(var k in fit) Assert(db.Items[k].Properties.Prefab.Path.EndsWith(".bundle"),"Compatible "+k);
     var sale=seller.Items.Single(x=>x.Id.ToString()==adapter.Offer(0));
     var price=seller.BarterScheme[sale.Id].Single().Single();
     Assert(sale.Template.ToString()==adapter.Id && price.Template.ToString()=="5696686a4bdc2da3298b456a" && price.Count==64 && seller.LoyalLevelItems[sale.Id]==2,"MP5K 1913 USD 64 LL2");
   }else Assert(!db.Items.ContainsKey(adapter.Id) && !allowed.Contains(adapter.Id) && !seller.Items.Any(x=>x.Id.ToString()==adapter.Offer(0)),"No item or trade for MP5K 1913");
   Assert(mfiOrig==JsonSerializer.Serialize(mfiProps,options) &&
      gripOrig==JsonSerializer.Serialize(db.Items[Plugin.GuardOriginal].Properties,options),"Stock handguard and MFI unchanged");
   var top=db.Items[upper].Properties.Slots.Single(x=>x.Name=="mod_mount").Properties.Filters.Single().Filter;
   Assert(top.Contains(Plugin.Mfi) && top.Count==(microExpected?2:1),"Factory MFI preserved");
   Assert(!root.TryGetProperty(Plugin.Grip,out _) && !root.TryGetProperty(Plugin.Micro,out _),"New parts do not overwrite native items");
   foreach(var (tpl,offer,label,active,usd,slotList) in new[]{
       (Plugin.Grip,Plugin.GripOffer,"K-MLOK",gripExpected,72,supported),
       (Plugin.Micro,Plugin.MicroOffer,"K-Micro",microExpected,48,top)}){
       Assert(!db.Items["5926c0df86f77462f647f764"].Properties.Slots.Any(x=>x.Properties.Filters.Any(f=>f.Filter.Contains(tpl))),label+" not added to MP5");
       if(!active){
          Assert(!db.Items.ContainsKey(tpl) && !slotList.Contains(tpl) && !seller.Items.Any(i=>i.Id.ToString()==offer),"No item or trade for "+label);
          continue;
       }
       var part=db.Items[tpl].Properties;
       Assert(slotList.Contains(tpl) && part.Prefab.Path==(tpl==Plugin.Grip?Plugin.GripKey:Plugin.MicroKey),label+" correct receiver and prefab");
       Assert(db.Handbook.Items.Single(i=>i.Id.ToString()==tpl).Price==usd*125 && db.Prices[tpl]==usd*125,label+" prices");
       foreach(var lang in locales.Languages.Keys) Assert(locales.Global[lang].Value[tpl+" ShortName"]==(tpl==Plugin.Grip?Cards.Grip.Short:Cards.Micro.Short),label+" "+lang);
       var sale=seller.Items.Single(i=>i.Id.ToString()==offer);
       var cost=seller.BarterScheme[sale.Id].Single().Single();
       Assert(sale.Template.ToString()==tpl && cost.Count==usd && cost.Template.ToString()=="5696686a4bdc2da3298b456a" && seller.LoyalLevelItems[sale.Id]==2,label+" LL2 USD "+usd);
       Assert(part.Slots.All(x=>x.Parent.ToString()==tpl && x.Required==false),label+" optional slots");
       if(tpl==Plugin.Grip){
          Assert(part.Weight==.235 && part.Ergonomics==12 && part.Recoil==-3,"Integrated grip stats");
          Assert(part.Slots.Count()==2 && part.Slots.Select(x=>x.Id).Distinct().Count()==2,"2 unique slots and no mod_foregrip");
          foreach(string n in new[]{"mod_mount_000","mod_mount_001"}){
             var f=part.Slots.Single(x=>x.Name==n).Properties.Filters.Single().Filter;
             Assert(f.Count==1 && f.Contains(Plugin.MiniRail),"Magpul 0.93 "+n);
          }
          Assert(db.Items[Plugin.MiniRail].Properties.Slots.Single().Name=="mod_tactical","Native tactical slot available");
       } else {
          var optic=part.Slots.Single();
          var choices=optic.Properties.Filters.Single().Filter;
          Assert(optic.Name=="mod_scope" && optic.Id.ToString()==Plugin.MicroSlot && choices.Count==10,"10 optic choices");
          Assert(choices.Contains("57ae0171245977343c27bfcf") && choices.Contains("570fd721d2720bc5458b4596") &&
             choices.Count(i=>db.Items[i].Properties.Slots.Any())==8 && !choices.Contains("57ac965c24597706be5f975c"),"PK-06, MRS, 8 bases, no SpecterDR");
          Assert(part.Weight==.042 && part.Recoil==0 && part.Ergonomics==0,"K-Micro stats");
       }
   }
   bool magExpected=args.Length==1 || (args[1]!="HKP-40" && args[1]!="both");
   Assert(!root.TryGetProperty(Plugin.Mag,out _) && magSnapshot==JsonSerializer.Serialize(db.Items[Plugin.Mag30].Properties,options),"Native 30-round magazine preserved");
   foreach(string gun in hosts) {
      var expectedFilter=originalFilters[gun];
      Assert(expectedFilter.Count==3 && expectedFilter.Contains(Plugin.Mag30),"3 native magazines");
      if (magExpected)expectedFilter.Add(Plugin.Mag);
      Assert(db.Items[gun].Properties.Slots.Single(x=>x.Name=="mod_magazine").Properties.Filters.Single().Filter.SetEquals(expectedFilter),"Magazine filter "+gun);
   }
   if (magExpected){
      var item=db.Items[Plugin.Mag];
      var prop=item.Properties;
      var stack=prop.Cartridges.Single();
      var originalStack=magOriginal.Cartridges.Single();
      var ammo=stack.Properties.Filters.Single().Filter;
      Assert(prop.Prefab.Path==Plugin.MagKey && item.Parent==db.Items[Plugin.Mag30].Parent,"HKP magazine category and prefab");
      Assert(stack.MaxCount==40 && stack.Parent.ToString()==Plugin.Mag && stack.Id.ToString()==Plugin.MagAmmo &&
         stack.Name==originalStack.Name && stack.Prototype==originalStack.Prototype && originalStack.MaxCount==30,"40 rounds, distinct cartridge slot");
      Assert(ammo.SetEquals(originalStack.Properties.Filters.Single().Filter) && ammo.Count==9,"All 9 vanilla 9x19 types");
      Assert(prop.Height==2 && prop.Width==1 && prop.Ergonomics==-6 && prop.Weight==.24 && prop.ExtraSizeDown==1 &&
         prop.MagAnimationIndex==magOriginal.MagAnimationIndex && prop.ReloadMagType==magOriginal.ReloadMagType &&
         prop.VisibleAmmoRangesString==magOriginal.VisibleAmmoRangesString && prop.LoadUnloadModifier==5 && prop.MalfunctionChance==.05,"HKP-40 stats and reload flags");
      var trade=seller.Items.Single(i=>i.Id.ToString()==Plugin.MagOffer);
      var price=seller.BarterScheme[trade.Id].Single().Single();
      Assert(trade.Template.ToString()==Plugin.Mag && seller.LoyalLevelItems[trade.Id]==2 && price.Count==54 &&
         price.Template.ToString()=="5696686a4bdc2da3298b456a" && db.Prices[Plugin.Mag]==6750 && db.Handbook.Items.Single(x=>x.Id.ToString()==Plugin.Mag).Price==6750,"HKP-40 Peacekeeper LL2 USD 54");
   } else Assert(!db.Items.ContainsKey(Plugin.Mag) && !seller.Items.Any(x=>x.Id.ToString()==Plugin.MagOffer),"No item or trade for HKP-40");
   bool utgExpected=args.Length==1 || (args[1]!="UTG PRO Ext" && args[1]!="both");
   if(utgExpected) {
      originalGuards.Add(Plugin.Utg);
      var cfg=db.Items[Plugin.Utg].Properties;
      Assert(cfg.Prefab.Path==Plugin.UtgKey && cfg.Weight==0.298 && cfg.Slots.Count()==7,"UTG black prefab and weight");
      Assert(cfg.ConflictingItems.Contains(Plugin.Mfi) && cfg.ConflictingItems.Contains(Plugin.LongMount),"UTG native optic mounts blocked");
      Assert(!supported.Contains(Plugin.Utg) && !sdBefore.Contains(Plugin.Utg),"UTG only MP5");
      Assert(cfg.Slots.Select(x=>x.Id).Distinct().Count()==7 && cfg.Slots.Select(x=>x.Name).Distinct().Count()==7,"UTG unique slots");
      foreach(var slot in cfg.Slots){
        var source=slot.Name=="mod_scope"?mfiProps:slot.Name.StartsWith("mod_tactical")?bt:mlok;
        var donorSlot=source.Slots.Single(x=>x.Name==(slot.Name=="mod_tactical_002"?"mod_tactical_000":slot.Name));
        Assert(slot.Parent.ToString()==Plugin.Utg && slot.Required==false &&
           slot.Properties.Filters.Single().Filter.SetEquals(donorSlot.Properties.Filters.Single().Filter),"UTG "+slot.Name);
      }
      var utgRow=seller.Items.Single(x=>x.Id.ToString()==Plugin.UtgOffer);
      Assert(utgRow.Template.ToString()==Plugin.Utg && seller.LoyalLevelItems[utgRow.Id]==2 && seller.BarterScheme[utgRow.Id].Single().Single().Count==168,"UTG LL2 USD 168");
   } else Assert(!db.Items.ContainsKey(Plugin.Utg) && !seller.Items.Any(x=>x.Id.ToString()==Plugin.UtgOffer),"No item or trade for UTG");
   bool sf=args.Length==1 || (args[1]!="328LMF" && args[1]!="both");
   var guards=db.Items[Plugin.FullReceiver].Properties.Slots.Single(x=>x.Name=="mod_handguard").Properties.Filters.Single().Filter;
   if(sf){
      originalGuards.Add(Plugin.SureGuard);
      var stock=db.Items[Plugin.SureGuard].Properties;
      Assert(stock.Prefab.Path==Plugin.SureKey && stock.Slots!=null && !stock.Slots.Any(),"328LMF no slots");
      Assert(db.Prices[Plugin.SureGuard]==19000 && db.Handbook.Items.Single(x=>x.Id.ToString()==Plugin.SureGuard).Price==19000,"Single handbook price");
      Assert(stock.CanSellOnRagfair==false && db.Items[Plugin.LightDonor].Properties.IsUnRemovable==false,"Original XC1 intact");
      Assert(Math.Abs(stock.Weight-.302)<.0001 && stock.Ergonomics==9 && stock.Recoil==-1,"328LMF equipped stats");
      var row=seller.Items.Single(x=>x.Id.ToString()==Plugin.SureOffer);
      Assert(row.Template.ToString()==Plugin.SureGuard && seller.LoyalLevelItems[row.Id]==2 &&
          seller.BarterScheme[row.Id].Single().Single().Count==152 &&
          !seller.Items.Any(x=>x.ParentId==row.Id.ToString()),"328LMF LL2 USD 152 / single item");
   } else Assert(!db.Items.ContainsKey(Plugin.SureGuard) &&
        !seller.Items.Any(x=>x.Id.ToString()==Plugin.SureOffer),"No item or trade for 328LMF");
   Assert(!db.Items.ContainsKey("6944d10f51a63ba8cc240003") &&
      !seller.Items.Any(x=>x.Id.ToString()=="6944d10f51a63ba8cc240011"),"No SF LED template or trade");
   Assert(guards.SetEquals(originalGuards) && !supported.Contains(Plugin.SureGuard),"328LMF MP5 only, retained all factory options");
   bool sdExpected=args.Length==1 || (args[1]!="SD Tri-Rail" && args[1]!="both");
   var sdCurrent=sdUpper.Slots.Single(x=>x.Name=="mod_handguard");
   Assert(sdCurrent.Required==true && sdCurrent.Id==sdSlot.Id && sdBefore.Contains(Plugin.SdOriginal) &&
       !guards.Contains(Plugin.SdId) && !supported.Contains(Plugin.SdId),"SD only, mandatory socket retained");
   Assert(OtherSdSlots()==sdSnapshot && SdParts()==untouched,"SD suppressor, ring, other slots and polymer guard unchanged");
   if(sdExpected){
      sdBefore.Add(Plugin.SdId);
      var cfg=db.Items[Plugin.SdId].Properties;
      Assert(cfg.Slots.Count()==3 && cfg.Slots.Select(x=>x.Id).Distinct().Count()==3 && cfg.Prefab.Path==Plugin.SdKey,"SD Tri-Rail three independent slots");
      Assert(cfg.Ergonomics==7 && cfg.Weight==.248 && cfg.Recoil==-2 && cfg.Width==2 && cfg.Height==1,"SD balance and size");
      Assert(db.Prices[Plugin.SdId]==17000 && db.Handbook.Items.Single(x=>x.Id.ToString()==Plugin.SdId).Price==17000,"SD handbook");
      foreach(var slot in cfg.Slots){
         var canonical=bt.Slots.Single(x=>x.Name==slot.Name);
         var targets=slot.Properties.Filters.Single().Filter;
         Assert(slot.Parent.ToString()==Plugin.SdId && slot.Required==false && slot.Id!=canonical.Id &&
              targets.SetEquals(canonical.Properties.Filters.Single().Filter),"SD "+slot.Name+" "+targets.Count);
         if(slot.Name=="mod_foregrip")
            Assert(targets.Count==41 && targets.All(x=>db.Items[x].Parent.ToString()=="55818af64bdc2d5b648b4570")
              && !targets.Overlaps(bt.Slots.Single(x=>x.Name=="mod_tactical_000").Properties.Filters.Single().Filter),"SD bottom grips only, no lights or mounts");
         else Assert(targets.Count==24 && targets.Contains(Plugin.LightDonor),"SD side devices including XC1");
      }
      var sdRow=seller.Items.Single(x=>x.Id.ToString()==Plugin.SdOffer);
      var sdPrice=seller.BarterScheme[sdRow.Id].Single().Single();
      Assert(sdRow.Template.ToString()==Plugin.SdId && sdPrice.Count==136 && sdPrice.Template.ToString()=="5696686a4bdc2da3298b456a" && seller.LoyalLevelItems[sdRow.Id]==2,"SD LL2 USD 136");
   } else Assert(!db.Items.ContainsKey(Plugin.SdId) && !seller.Items.Any(x=>x.Id.ToString()==Plugin.SdOffer),"No item or trade for SD Tri-Rail");
   Assert(sdCurrent.Properties.Filters.Single().Filter.SetEquals(sdBefore),"SD native filter retained");
   int count=(utgExpected?1:0)+expected.Length+(sdExpected?1:0)+(sf?1:0)+(magExpected?1:0)+(guardExpected?1:0)+(miExpected?1:0)+(gripExpected?1:0)+(railExpected?1:0)+(microExpected?1:0);
   Assert(seller.Items.Count==original+count,"Assort size");
   var added = seller.Items.Skip(original).ToArray();
   Assert(added.Select(x=>x.Id).Distinct().Count()==added.Length,"Unique offer IDs");
   Assert(originalItems==JsonSerializer.Serialize(seller.Items.Take(original).ToList(),options),"Native offers untouched");
   Assert(added.All(x=>x.ParentId=="hideout" && x.SlotId=="hideout" && x.Template.ToString()!="5d2f0d8048f0356c925bc3b0"),"Only parts, no gun assemblies");
   Assert(seller.BarterScheme.Count==barters+count && seller.LoyalLevelItems.Count==levels+count,"One price and level per loose part");
   if(args.Length==1){
      Assert(count==11,"Eleven independent offers");
      foreach(string lang in new[]{"ru","en"}){
        var store=locales.Global[lang].Value;
        var names=new HashSet<string>();
        foreach(var offer in added){
           var id=offer.Template.ToString();
           string name=store[id+" Name"],brief=store[id+" ShortName"],description=store[id+" Description"];
           Assert(names.Add(brief) && name.Length>=12 && brief.Length>=3 && description.Length>45 &&
             !description.Contains("mod_") && !description.Contains("LL2") && !description.Contains("$"),lang+" card: "+brief);
           Console.WriteLine("CARD|"+lang+"|"+id+"|"+brief+"|"+name+"|"+description);
        }
      }
   }
   foreach(var spec in Plugin.Models){
     var id=spec.Id;
     if(!expected.Contains(spec)){
       Assert(!db.Items.ContainsKey(id) && !allowed.Contains(id) && !added.Any(x=>x.Template.ToString()==id),"No item or trade for "+spec.Label);
       continue;
     }
     var props=db.Items[id].Properties;
     Assert(props.Prefab.Path==spec.Bundle && db.Items[donor].Properties.Prefab.Path!=spec.Bundle,"Registered "+spec.Label+", donor untouched");
     Assert(allowed.Contains(id),"Receiver accepts "+spec.Label);
     Assert(db.Handbook.Items.Single(h=>h.Id.ToString()==id).Price==16000 && db.Prices[id]==16000,"Handbook and prices");
     Assert(props.Weight==(spec==Plugin.BtStock?0.346:0.48) && props.Ergonomics==(spec == Plugin.BtStock ? 8 : 7) && props.Recoil==(spec==Plugin.BtStock?-22:-23) && props.Foldable==false,"Stock stats");
     foreach(var lang in locales.Languages.Keys) {
        var global=locales.Global[lang].Value;
        Assert(global[id+" ShortName"]==spec.Card.Short && global[id+" Name"]==(lang=="ru"?spec.NameRu:spec.NameEn),"Locale "+lang);
     }
     var loose=added.Single(i=>i.Id.ToString()==spec.Offer(0));
     var price=seller.BarterScheme[loose.Id].Single().Single();
     Assert(loose.Template.ToString()==id && price.Template.ToString()=="5696686a4bdc2da3298b456a" && price.Count==128 && seller.LoyalLevelItems[loose.Id]==2,"LL2 USD 128");
     foreach(var j in Enumerable.Range(1,8)){
        var retired=spec.Offer(j);
        Assert(!seller.Items.Any(x=>x.Id.ToString()==retired) && !seller.BarterScheme.ContainsKey(retired) && !seller.LoyalLevelItems.ContainsKey(retired),"No kit entry "+retired);
     }
   }
   offers.OnLoadAsync(default).GetAwaiter().GetResult();
   Assert(seller.Items.Count==original+count,"No duplicate trades");
 }
}
