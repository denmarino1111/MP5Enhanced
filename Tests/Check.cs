using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using Denmarino.MP5K.Server;
using System.Reflection;

static class Verify
{
    static void Check(bool ok,string test) {
        if (!ok) throw new Exception(test);
        Console.WriteLine("OK  "+test);
    }
    static string Apply(Dictionary<MongoId, TemplateItem> items, bool expected) {
        var args = new object[]{items,false};
        var method = typeof(Plugin).GetMethod("Apply", BindingFlags.Static|BindingFlags.NonPublic);
        string res = (string)method.Invoke(null,args);
        Check((bool)args[1] == expected,res);
        return res;
    }
    public static void Main(string[] args)
    {
        var metadata = new Metadata();
        Check(metadata.ModGuid == "com.denmarino.mp5k" && metadata.Author == "Denmarino" && metadata.Name == "MP5Enhanced", "Forge server identity");
        Check(metadata.Version.ToString() == "2.0.2" && metadata.License == "All rights reserved", "Release version and license");
        Check(metadata.SptVersion.IsSatisfied(new SemanticVersioning.Version("5.0.0")), "SPT 5.0.0");
        using var json = JsonDocument.Parse(File.ReadAllBytes(args[0]));
        var input = json.RootElement;
        const string target = "5d2f261548f03576f500e7b7";
        const string mp5k = "5d2f0d8048f0356c925bc3b0";
        const string mp5 = "5926c0df86f77462f647f764";
        const string adapter = "5c0000c00db834001a6697fc";
        const string sleeve = "5926e16e86f7742f5a0f7ecb";
        const string a2 = "5926d3c686f77410de68ebc8";
        const string a3 = "5926d40686f7740f152b6b7e";
        const string cap = "5d2f25bc48f03502573e5d85";
        const string direct = "59bffc1f86f77435b128b872";
        const string hybrid = "59bffbb386f77435b379b9c2";
        string[] old = {"5c7e8fab2e22165df16b889b","5c6165902e22160010261b28","5a32a064c4a28200741e22de","5a9fb739a2750c003215717f"};
        string[] brakes = {"615d8df08004cc50514c3236","5c07c5ed0db834001b73571c"};
        var opts = new JsonSerializerOptions {
            Converters = { new SPTarkov.Server.Core.Utils.Json.Converters.StringToMongoIdConverter() },
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
        var items = new Dictionary<MongoId,TemplateItem>();
        foreach(var id in old.Concat(brakes).Concat(new[]{target,mp5k,mp5,adapter,sleeve,cap,a2,a3,direct,hybrid,"5926c3b286f774640d189b6b","5d2f2d5748f03572ec0c0139","5d2f259b48f0355a844acd74","5926d2be86f774134d668e4e"})){
            var entry = input.GetProperty(id);
            var props = entry.GetProperty("_props");
            var slots = JsonSerializer.Deserialize<Slot[]>(props.GetProperty("Slots").GetRawText(),opts);
            items[id] = new TemplateItem {Id = id, Parent = entry.GetProperty("_parent").GetString(),
                Properties = new TemplateItemProperties { Slots=slots, ConflictingItems=props.GetProperty("ConflictingItems").EnumerateArray().Select(x=>new MongoId(x.GetString())).ToHashSet() }};
        }
        var rec=items[target].Properties;
        var original=rec.Slots.ToArray();
        var originalJson=JsonSerializer.Serialize(original,opts);
        var others=items.Values.Where(x=>x.Id.ToString()!=target).Select(x=>x.Properties.Slots);
        var otherJson=JsonSerializer.Serialize(others,opts);
        Slot Get(string id,string slot="mod_muzzle")=>items[id].Properties.Slots.Single(x=>x.Name==slot);
        HashSet<MongoId> Ids(string id,string slot="mod_muzzle")=>Get(id,slot).Properties.Filters.Single().Filter;
        HashSet<MongoId> Set(params string[] ids)=>ids.Select(x=>new MongoId(x)).ToHashSet();
        Check(Ids(mp5k,"mod_reciever").SetEquals(Set(target)),"MP5K receiver identity");
        Check(Ids(target,"mod_stock").SetEquals(Set(cap)),"Original stock list");
        Apply(items,true);
        var m=Get(target);
        Check(m.Required==false && m.Parent.Equals(new MongoId(target)) &&
            m.Prototype==Get(mp5).Prototype && m.Id.ToString()=="69211ab853d24a20864b45ca","Optional slot, stable ID and parent");
        Check(Ids(target).SetEquals(Ids(mp5)) && Ids(target).SetEquals(Set(sleeve,adapter)),"Two original adapters");
        Check(Ids(sleeve).SetEquals(Set(brakes)),"Two brakes via sleeve");
        Check(Ids(adapter).SetEquals(Set(old.Concat(brakes).Append(direct).ToArray())),"Seven choices via Navy");
        Check(Ids(direct).SetEquals(Set(hybrid)),"Hybrid 46 via Direct Thread");
        Check(Ids(target,"mod_stock").SetEquals(Set(cap,a2,a3)) && Get(target,"mod_stock").Required==true &&
            Get(target,"mod_stock").Id==original.Single(s=>s.Name=="mod_stock").Id,"A2, A3 and original cap, required slot preserved");
        Check(original.Where(x=>x.Name!="mod_stock").All(x=>ReferenceEquals(Get(target,x.Name),x)),"Unrelated slots unchanged");
        Check(otherJson==JsonSerializer.Serialize(others,opts) && originalJson==JsonSerializer.Serialize(original,opts),"No edits to other templates or old filters");
        Check(!input.GetRawText().Contains(m.Id.ToString()),"No slot ID collision");
        var output=JsonSerializer.SerializeToElement(m,opts);
        Check(output.GetProperty("_required").GetBoolean()==false &&
            output.GetProperty("_parent").GetString()==target &&
            output.GetProperty("_props").GetProperty("filters")[0].GetProperty("Filter").GetArrayLength()==2,
            "Serialized slot");
        string first=JsonSerializer.Serialize(rec.Slots,opts);
        Apply(items,true);
        Check(first==JsonSerializer.Serialize(rec.Slots,opts),"Idempotence");

        var manifest=JsonSerializer.Deserialize<SPTarkov.Server.Core.Models.Spt.Bundles.BundleManifest>(
            File.ReadAllText(args[1]),new JsonSerializerOptions { PropertyNameCaseInsensitive=true });
        var choices=Set(cap,a2,a3);
        Check(manifest.Manifest.Count()==11 && manifest.Manifest.Single(x=>x.Key==Plugin.UtgKey).DependencyKeys.Single()==Plugin.GuardDependency && manifest.Manifest.Single(x=>x.Key==Plugin.SdKey).DependencyKeys.Single()==Plugin.GuardDependency && manifest.Manifest.Single(x=>x.Key==Plugin.SureKey).DependencyKeys.Single()==Plugin.GuardDependency && manifest.Manifest.Single(x=>x.Key==Plugin.MagKey).DependencyKeys.Single()==Plugin.MagDep && !manifest.Manifest.Any(x=>x.Key=="dm_mp5k_pdw.bundle"),"Eleven bundles, no K-PDW");
        Check(manifest.Manifest.Single(x=>x.Key==Plugin.GuardKey).DependencyKeys.Single()==Plugin.GuardDependency,"Native TL-99 dependency");
        Check(manifest.Manifest.Single(x=>x.Key==Plugin.MiKey).DependencyKeys.Single()==Plugin.GuardDependency,"MI asset dependency");
        Check(Plugin.Handguards.Append(Plugin.SdGuard).SelectMany(h=>new[]{h.Id,h.SlotId(0),h.SlotId(1),h.SlotId(2),h.Offer}).Distinct().Count()==20,"Unique guard IDs");
        foreach(var spec in Plugin.Models) {
            var details=Plugin.StockDetails(spec);
            var bundle=manifest.Manifest.Single(x=>x.Key==spec.Bundle);
            using (var stream = File.OpenRead(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(args[1]),"bundles",bundle.Key)))
                Check(new SPTarkov.Server.Core.Utils.FileUtil().VerifyBundleHeaderAsync(stream, default).GetAwaiter().GetResult(), "SPT bundle header");
            Check(bundle.Key==details.OverrideProperties.Prefab.Path && bundle.DependencyKeys.Single()==
                input.GetProperty(cap).GetProperty("_props").GetProperty("Prefab").GetProperty("path").GetString(),
                "Bundle key and native dependency");
            Check(!input.TryGetProperty(spec.Id,out _) && details.ItemTplToClone.ToString()==a3 &&
                details.ParentId.ToString()==input.GetProperty(a3).GetProperty("_parent").GetString() &&
                details.Locales["ru"].ShortName==spec.Card.Short && details.Locales["en"].ShortName==spec.Card.Short,
                "New ID, base class, localized names");
            const string usd="5696686a4bdc2da3298b456a";
            items[usd]=new TemplateItem{Properties=new TemplateItemProperties(),Id=input.GetProperty(usd).GetProperty("_id").GetString()};
            var offers=new TraderAssort {Items=new(),BarterScheme=new(),LoyalLevelItems=new()};
            Check(!Plugin.AttachStock(items,spec) && !Offers.Add(items,offers,spec) && offers.Items.Count==0,"No stock without registration");
            items[details.NewId]=new TemplateItem {Id=details.NewId, Parent=details.ParentId,
                Name=details.NewItemName, Properties=details.OverrideProperties};
            choices.Add(spec.Id);
            Check(Plugin.AttachStock(items,spec) && Plugin.AttachStock(items,spec) &&
                Ids(target,"mod_stock").SetEquals(choices) &&
                !Ids(mp5,"mod_stock").Contains(details.NewId), "MP5K only, all registered options, no duplicate");
            Check(Offers.Add(items,offers,spec),"Standalone stock");
            Check(!Offers.Add(items,offers,spec) && offers.Items.Count==1 &&
                offers.BarterScheme.Count==1 && offers.LoyalLevelItems.Count==1,"No kits or duplicates");
            var root=offers.Items.Single();
            var cost=offers.BarterScheme[root.Id].Single().Single();
            Check(root.ParentId=="hideout" && root.Template==details.NewId &&
                offers.LoyalLevelItems[root.Id]==2 && cost.Template.ToString()==usd && cost.Count==128,"LL2 USD 128");
            var invalid=new TraderAssort {Items=new(),BarterScheme=new(),LoyalLevelItems=new()};
            items.Remove(usd);
            Check(!Offers.Add(items,invalid,spec) && invalid.Items.Count==0 &&
                invalid.BarterScheme.Count==0,"No partial offer on missing currency");
        }
        Check(Ids(target,"mod_stock").SetEquals(Set(a2,a3,cap,Plugin.Classic.Id,Plugin.BtStock.Id)),"5 distinct choices");
        Apply(items,true);
        Check(Ids(target,"mod_stock").SetEquals(choices),"Reapply preserves all stocks");
        rec.Slots=original.Append(m with {Properties=new SlotProperties{Filters=new[]{new SlotFilter{Filter=Set(old)}}}});
        Apply(items,true);
        Check(Ids(target).SetEquals(Set(sleeve,adapter)) && !Ids(target).Overlaps(Set(old)),"1.0 filter replaced");
        rec.Slots=original.Append(m with {Id=new MongoId(), Required=true});
        Apply(items,false);
        Check(Get(target).Required==true,"Keep foreign required slot");
        rec.Slots=original;
        foreach (var (missing,other) in new[]{(a2,a3),(a3,a2)}) {
            var saved=items[missing]; items.Remove(missing);
            Apply(items,true);
            Check(Ids(target,"mod_stock").SetEquals(Set(cap,other)) && Ids(target).SetEquals(Ids(mp5)),"Missing stock handled independently");
            items[missing]=saved; rec.Slots=original;
        }
        var conflicts=items[a3].Properties.ConflictingItems;
        conflicts.Add(target);
        Apply(items,true);
        Check(Ids(target,"mod_stock").SetEquals(Set(cap,a2)),"Respect A3 conflict");
        conflicts.Remove(target); rec.Slots=original;
        Ids(mp5,"mod_stock").Remove(a3);
        Apply(items,true);
        Check(Ids(target,"mod_stock").SetEquals(Set(cap,a2)),"Respect MP5 filter");
        Ids(mp5,"mod_stock").Add(a3); rec.Slots=original;
        items.Remove(adapter);
        Apply(items,false);
        Check(originalJson==JsonSerializer.Serialize(rec.Slots,opts),"Rollback on invalid donor");
        items.Remove(target);
        Apply(items,false);
    }
}
