using System.Collections.Generic;
using Verse;

namespace Lilly.MultiStoryteller
{
    public sealed class MultiStorytellerProfile : IExposable
    {
        public string sourceDefName;
        public string customDefName;
        public string label;
        public string description;
        public bool visible = true;
        public List<StorytellerFieldOverride> fieldOverrides = new List<StorytellerFieldOverride>();
        public bool hasCustomComponentLayout;
        public List<StorytellerComponentEntry> componentLayout = new List<StorytellerComponentEntry>();

        public MultiStorytellerProfile() { }

        public MultiStorytellerProfile(string source, string custom, string customLabel)
        {
            sourceDefName = source;
            customDefName = custom;
            label = customLabel;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref sourceDefName, "sourceDefName");
            Scribe_Values.Look(ref customDefName, "customDefName");
            Scribe_Values.Look(ref label, "label");
            Scribe_Values.Look(ref description, "description");
            Scribe_Values.Look(ref visible, "visible", true);
            Scribe_Collections.Look(ref fieldOverrides, "fieldOverrides", LookMode.Deep);
            Scribe_Values.Look(ref hasCustomComponentLayout, "hasCustomComponentLayout", false);
            Scribe_Collections.Look(ref componentLayout, "componentLayout", LookMode.Deep);
            if (fieldOverrides == null) fieldOverrides = new List<StorytellerFieldOverride>();
            if (componentLayout == null) componentLayout = new List<StorytellerComponentEntry>();
        }
    }

    public sealed class StorytellerComponentEntry : IExposable
    {
        public int sourceIndex = -1;
        public string typeName;
        public StorytellerComponentEntry() { }
        public StorytellerComponentEntry(int sourceIndex, string typeName = null)
        {
            this.sourceIndex = sourceIndex;
            this.typeName = typeName;
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref sourceIndex, "sourceIndex", -1);
            Scribe_Values.Look(ref typeName, "typeName");
        }
    }

    public sealed class StorytellerFieldOverride : IExposable
    {
        public string path;
        public string value;
        public StorytellerFieldOverride() { }
        public StorytellerFieldOverride(string fieldPath, string fieldValue)
        {
            path = fieldPath;
            value = fieldValue;
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref path, "path");
            Scribe_Values.Look(ref value, "value");
        }
    }
}
