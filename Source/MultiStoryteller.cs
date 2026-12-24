using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.MultiStoryteller
{
    public sealed class MultiSettings : ModSettings
    {
        public List<string> extraDefs = new List<string>();
        public override void ExposeData()
        {
            Scribe_Collections.Look(ref extraDefs, "extraDefs", LookMode.Value);
            if (extraDefs == null) extraDefs = new List<string>();
        }
    }

    public sealed class MultiMod : Mod
    {
        public static MultiSettings Settings;
        private Vector2 scroll;
        private string search = "";
        public MultiMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<MultiSettings>();
            new Harmony("Lilly.MultiStoryteller").PatchAll(typeof(MultiMod).Assembly);
        }
        public override string SettingsCategory() => "Lilly Multi Storyteller";
        public override void DoSettingsWindowContents(Rect rect)
        {
            var top = new Rect(rect.x, rect.y, rect.width, 30f);
            Widgets.Label(new Rect(top.x, top.y, 80f, 30f), "LMS.Search".Translate());
            search = Widgets.TextField(new Rect(top.x + 80f, top.y, top.width - 80f, 30f), search);
            Widgets.Label(new Rect(rect.x, rect.y + 34f, rect.width, 28f),
                "LMS.Total".Translate(Settings.extraDefs.Count));
            var defs = DefDatabase<StorytellerDef>.AllDefsListForReading
                .Where(d => d != null && (string.IsNullOrEmpty(search) ||
                    (d.label ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (d.defName ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(d => d.modContentPack?.Name).ThenBy(d => d.label).ToList();
            var view = new Rect(rect.x, rect.y + 66f, rect.width, rect.height - 66f);
            var inner = new Rect(0f, 0f, view.width - 20f, defs.Count * 36f);
            Widgets.BeginScrollView(view, ref scroll, inner);
            for (int i = 0; i < defs.Count; i++)
            {
                var d = defs[i];
                int count = Settings.extraDefs.Count(x => x == d.defName);
                float y = i * 36f;
                Widgets.Label(new Rect(0f, y, inner.width - 200f, 32f),
                    (d.modContentPack?.Name ?? "") + " / " + d.LabelCap);
                if (Widgets.ButtonText(new Rect(inner.width - 196f, y, 44f, 30f), "-"))
                {
                    int index = Settings.extraDefs.LastIndexOf(d.defName);
                    if (index >= 0) Settings.extraDefs.RemoveAt(index);
                }
                Widgets.Label(new Rect(inner.width - 146f, y, 80f, 30f), count.ToString());
                if (Widgets.ButtonText(new Rect(inner.width - 62f, y, 58f, 30f), "+"))
                    Settings.extraDefs.Add(d.defName);
            }
            Widgets.EndScrollView();
        }
        public override void WriteSettings() { base.WriteSettings(); }
    }

    // Each entry owns a separate Storyteller, including its incident queue.
    public sealed class ExtraEntry : IExposable
    {
        public string defName;
        public Storyteller storyteller;
        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName");
            Scribe_Deep.Look(ref storyteller, "storyteller");
        }
    }

    public sealed class MultiGame : GameComponent
    {
        private List<ExtraEntry> entries = new List<ExtraEntry>();
        private bool synced;
        private int lastSettingsHash;
        public MultiGame(Game game) { }
        public override void ExposeData()
        {
            Scribe_Collections.Look(ref entries, "lillyExtraStorytellers", LookMode.Deep);
            if (entries == null) entries = new List<ExtraEntry>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit) synced = false;
        }
        private void Sync()
        {
            var settings = MultiMod.Settings;
            if (settings == null) return;
            var names = settings.extraDefs;
            int hash = 17;
            foreach (var n in names) hash = unchecked(hash * 31 + (n?.GetHashCode() ?? 0));
            if (synced && hash == lastSettingsHash) return;
            var old = new Dictionary<string, Queue<ExtraEntry>>();
            foreach (var e in entries)
            {
                if (e == null || e.defName == null || e.storyteller == null) continue;
                if (!old.TryGetValue(e.defName, out var q)) old[e.defName] = q = new Queue<ExtraEntry>();
                q.Enqueue(e);
            }
            var next = new List<ExtraEntry>();
            var main = Current.Game?.storyteller;
            if (main?.def == null || main.difficultyDef == null) return;
            foreach (var name in names)
            {
                if (string.IsNullOrEmpty(name)) continue;
                var def = DefDatabase<StorytellerDef>.GetNamedSilentFail(name);
                if (def == null) continue;
                if (old.TryGetValue(name, out var q) && q.Count > 0) next.Add(q.Dequeue());
                else next.Add(new ExtraEntry { defName = name,
                    storyteller = new Storyteller(def, main.difficultyDef, main.difficulty) });
            }
            entries = next;
            lastSettingsHash = hash;
            synced = true;
        }
        public void TickExtras()
        {
            Sync();
            foreach (var e in entries)
            {
                if (e?.storyteller == null) continue;
                var previous = Context.Current;
                try
                {
                    Context.Current = e.storyteller;
                    e.storyteller.StorytellerTick();
                }
                catch (Exception ex)
                {
                    Log.ErrorOnce("[Lilly Multi Storyteller] Extra storyteller tick failed: " + ex,
                        17830241);
                }
                finally { Context.Current = previous; }
            }
        }
    }

    internal static class Context
    {
        [ThreadStatic] internal static Storyteller Current;
    }

    [HarmonyPatch(typeof(Find), nameof(Find.Storyteller), MethodType.Getter)]
    internal static class FindStorytellerPatch
    {
        private static bool Prefix(ref Storyteller __result)
        {
            if (Context.Current == null) return true;
            __result = Context.Current;
            return false;
        }
    }

    [HarmonyPatch(typeof(Storyteller), nameof(Storyteller.StorytellerTick))]
    internal static class StorytellerTickPatch
    {
        private static void Postfix(Storyteller __instance)
        {
            if (Context.Current != null || Current.Game == null ||
                !ReferenceEquals(__instance, Current.Game.storyteller)) return;
            Current.Game.GetComponent<MultiGame>()?.TickExtras();
        }
    }
}
