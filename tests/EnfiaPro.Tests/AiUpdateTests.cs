using System.IO;
using System.Text.Json.Nodes;
using EnfiaPro.Services;
using Xunit;
namespace EnfiaPro.Tests;

/// Ενημέρωση κανόνων με Claude: το patch εφαρμόζεται σε αντίγραφο, ελέγχεται και δεν αγγίζει παλιές περιόδους χωρίς προειδοποίηση.
public class AiUpdateTests
{
    static string Rules() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "rules.json"));
    static readonly DateTime Now = new(2026, 11, 2);

    [Fact] public void CurrentRules_PassValidation() => Assert.Empty(AiUpdate.Validate(JsonNode.Parse(Rules())!));

    [Theory] [InlineData("2026.64", "2026.64.u1")] [InlineData("2026.64.u1", "2026.64.u2")] [InlineData("2026.64.u9", "2026.64.u10")]
    public void NextVersion(string a, string b) => Assert.Equal(b, AiUpdate.NextVersion(a));

    [Fact] public void ExtractJson_FromChatAnswer()
    {
        var t = "Εδώ η πρόταση:\n```json\n{\"summary\":\"x\",\"ops\":[]}\n```\nΤο report…";
        Assert.Equal("{\"summary\":\"x\",\"ops\":[]}", AiUpdate.ExtractJson(t));
        Assert.Equal("{\"a\":1}", AiUpdate.ExtractJson("κείμενο {\"a\":1} τέλος"));
    }

    [Fact] public void AddNewEra_ClosesPrevious_Ok()
    {
        var rj = Rules(); var root = JsonNode.Parse(rj)!; int n = root["agriInheritance"]!["eras"]!.AsArray().Count;
        var last = root["agriInheritance"]!["eras"]![n - 1]!;
        string patch = "{\"summary\":\"δοκιμή\",\"ops\":[{\"op\":\"replace\",\"path\":\"/agriInheritance/eras/" + (n - 1) + "/to\",\"value\":\"2030-12-31\"}," +
                       "{\"op\":\"add\",\"path\":\"/agriInheritance/eras/-\",\"value\":" + last.ToJsonString().Replace(last["from"]!.GetValue<string>(), "2031-01-01").Replace(last["to"]!.GetValue<string>(), "2031-12-31") + "}]}";
        // η τελευταία περίοδος κλείνει στις 2030-12-31 και η νέα ξεκινά 2031-01-01 → χωρίς επικάλυψη
        var r = AiUpdate.ApplyPatch(rj, patch, Now);
        Assert.True(r.Ok, string.Join("; ", r.Errors));
        Assert.Equal(n + 1, JsonNode.Parse(r.Json!)!["agriInheritance"]!["eras"]!.AsArray().Count);
        Assert.Equal("2030-12-31", JsonNode.Parse(r.Json!)!["agriInheritance"]!["eras"]![n - 1]!["to"]!.GetValue<string>());
        Assert.Contains(r.Changes, c => c.Op == "add" && c.Path.StartsWith("/changelog"));      // αυτόματη εγγραφή ιστορικού
        Assert.EndsWith(".u1", JsonNode.Parse(r.Json!)!["version"]!.GetValue<string>());
        Assert.Empty(r.Changes.Where(c => c.Warn));                                               // κλείσιμο περιόδου = ασφαλές
    }

    [Fact] public void OverlappingEra_IsRejected()
    {
        var rj = Rules(); var root = JsonNode.Parse(rj)!; var eras = root["agriInheritance"]!["eras"]!.AsArray(); var last = eras[^1]!;
        string val = last.ToJsonString().Replace(last["from"]!.GetValue<string>(), "2000-01-01");                // νέα περίοδος που επικαλύπτει υπάρχουσες
        var r = AiUpdate.ApplyPatch(rj, "{\"summary\":\"x\",\"ops\":[{\"op\":\"add\",\"path\":\"/agriInheritance/eras/-\",\"value\":" + val + "}]}", Now);
        Assert.False(r.Ok); Assert.Contains(r.Errors, e => e.Contains("επικαλύπτονται"));
    }

    [Fact] public void ReplacingExistingValue_IsWarned()
    {
        var rj = Rules(); var root = JsonNode.Parse(rj)!; var era0 = root["agriInheritance"]!["eras"]![0]!;
        string key = era0["old"] != null ? "/agriInheritance/eras/0/old/exemptPerStremma" : "/agriInheritance/eras/0/note";
        var r = AiUpdate.ApplyPatch(rj, "{\"summary\":\"x\",\"ops\":[{\"op\":\"replace\",\"path\":\"" + key + "\",\"value\":1}]}", Now);
        Assert.Contains(r.Changes, c => c.Warn && c.Op == "replace");
    }

    [Fact] public void Remove_IsForbidden()
    {
        var r = AiUpdate.ApplyPatch(Rules(), "{\"summary\":\"x\",\"ops\":[{\"op\":\"remove\",\"path\":\"/sources/0\"}]}", Now);
        Assert.False(r.Ok); Assert.Contains(r.Errors, e => e.Contains("remove"));
    }

    [Fact] public void BadPath_BadJson_EmptyOps()
    {
        Assert.False(AiUpdate.ApplyPatch(Rules(), "{\"ops\":[{\"op\":\"add\",\"path\":\"/nope/x/-\",\"value\":1}]}", Now).Ok);
        Assert.False(AiUpdate.ApplyPatch(Rules(), "όχι json", Now).Ok);
        var e = AiUpdate.ApplyPatch(Rules(), "{\"summary\":\"Καμία αλλαγή\",\"ops\":[]}", Now);
        Assert.False(e.Ok); Assert.Empty(e.Errors); Assert.NotEmpty(e.Warnings);
    }

    [Fact] public void FullRulesFile_AcceptedAsResult_AndDiffShown()
    {
        var rj = Rules(); var root = JsonNode.Parse(rj)!; root["sources"]!.AsArray().Add("νέα πηγή δοκιμής");
        var r = AiUpdate.ApplyPatch(rj, root.ToJsonString(), Now);
        Assert.True(r.Ok, string.Join("; ", r.Errors)); Assert.Contains(r.Changes, c => c.Path.StartsWith("/sources") && c.Op == "add");
    }

    [Fact] public void Package_And_Install_UseTempFolders()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "EnfiaAi-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp);
        try
        {
            var dir = AiUpdate.CreatePackage(Rules(), new[] { new LawAlert("a", "t", "Τροποποίηση ΚΦΠ κληρονομιά", "d", "http://x") }, new[] { new AiUpdate.LawDoc("ν.9999/2027", "Άρθρο 1 …", "(ανάλυση)") }, Now, tmp);
            foreach (var f in new[] { "INSTRUCTIONS.md", "rules.json", "SCHEMA.md", "alerts.md", "PASTE_TO_CLAUDE.md" }) Assert.True(File.Exists(Path.Combine(dir, f)), f);
            Assert.Single(Directory.GetFiles(Path.Combine(dir, "laws")));
            Assert.Equal(dir, File.ReadAllText(Path.Combine(tmp, "latest.txt")).Trim('﻿'));
            var paste = File.ReadAllText(Path.Combine(dir, "PASTE_TO_CLAUDE.md")); Assert.Contains("ν.9999/2027", paste); Assert.Contains("/inheritanceTax", paste);
            var prev = AiUpdate.BackupFolderOverride; AiUpdate.BackupFolderOverride = Path.Combine(tmp, "bak");
            try
            {
                var target = Path.Combine(tmp, "user-rules.json"); var (bak, t) = AiUpdate.Install(Rules(), "{\"old\":1}", target);
                Assert.True(File.Exists(bak)); Assert.Equal("{\"old\":1}", File.ReadAllText(bak).Trim('﻿')); Assert.True(File.Exists(t));
            }
            finally { AiUpdate.BackupFolderOverride = prev; }
        }
        finally { try { Directory.Delete(tmp, true); } catch { } }
    }

    [Fact] public void ActiveRules_UserFileWins_OnlyIfNotOlderThanBundled()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "EnfiaAiAct-" + Guid.NewGuid().ToString("N") + ".json"); var prev = RulesRepository.UserFileOverride;
        try
        {
            RulesRepository.UserFileOverride = tmp;
            Assert.Equal(RulesRepository.BundledFile, RulesRepository.ActivePath());                                   // δεν υπάρχει αρχείο χρήστη
            var root = JsonNode.Parse(File.ReadAllText(RulesRepository.BundledFile))!; string bv = root["version"]!.GetValue<string>();
            root["version"] = AiUpdate.NextVersion(bv); File.WriteAllText(tmp, root.ToJsonString());
            Assert.Equal(tmp, RulesRepository.ActivePath());                                                           // 2026.64.u1 > 2026.64
            root["version"] = "2000.01"; File.WriteAllText(tmp, root.ToJsonString());
            Assert.Equal(RulesRepository.BundledFile, RulesRepository.ActivePath());                                   // παλιό αρχείο χρήστη: υπερισχύουν οι νεότεροι ενσωματωμένοι
        }
        finally { RulesRepository.UserFileOverride = prev; try { File.Delete(tmp); } catch { } }
    }
}
