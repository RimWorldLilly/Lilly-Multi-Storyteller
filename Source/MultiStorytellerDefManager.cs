using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.MultiStoryteller
{
    public static class MultiStorytellerDefManager
    {
        private static readonly HashSet<string> registered = new HashSet<string>();
        private static List<Type> availableComponentTypes;

        public static void RegisterSavedProfiles()
        {
            if (MultiMod.Settings == null || MultiMod.Settings.profiles == null)
                return;
            foreach (MultiStorytellerProfile profile in MultiMod.Settings.profiles)
            {
                if (profile == null)
                    continue;

                try
                {
                    Register(profile);
                }
                catch (Exception ex)
                {
                    Log.Error("[Lilly Multi Storyteller] Exception while registering saved profile. Source=" +
                        profile.sourceDefName + ", Clone=" + profile.customDefName + ": " + ex);
                }
            }
        }

        public static bool Register(MultiStorytellerProfile profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.sourceDefName) || string.IsNullOrEmpty(profile.customDefName))
                return false;

            if (registered.Contains(profile.customDefName))
            {
                StorytellerDef registeredDef = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
                if (registeredDef != null)
                {
                    ApplyProfileMetadata(registeredDef, profile);
                    return true;
                }

                // The in-memory registration marker must not prevent recovery when the Def vanished.
                registered.Remove(profile.customDefName);
                Log.Warning("[Lilly Multi Storyteller] Registered clone is missing from DefDatabase; rebuilding: " +
                    profile.customDefName);
            }

            if (DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName) != null)
            {
                Log.Error("[Lilly Multi Storyteller] Cannot register clone because Def name is already used: " + profile.customDefName);
                return false;
            }

            StorytellerDef source = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.sourceDefName);
            if (source == null)
            {
                Log.Warning("[Lilly Multi Storyteller] Source StorytellerDef not found: " + profile.sourceDefName);
                return false;
            }

            StorytellerDef clone = DeepCloneUtility.Clone(source);
            ApplyComponentLayout(clone, profile);
            ApplyOverrides(clone, profile);
            clone.defName = profile.customDefName;
            clone.label = string.IsNullOrEmpty(profile.label) ? "Custom " + source.label : profile.label;
            clone.description = string.IsNullOrEmpty(profile.description) ? source.description : profile.description;
            clone.listVisible = profile.visible;
            clone.listOrder = Math.Max(source.listOrder + 1, 10000 + MultiMod.Settings.profiles.IndexOf(profile));
            clone.ResolveDefNameHash();
            clone.ClearCachedData();

            DefDatabase<StorytellerDef>.Add(clone);
            clone.ResolveReferences();
            registered.Add(clone.defName);
            return true;
        }

        public static bool EnsureRegistered(MultiStorytellerProfile profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.sourceDefName) ||
                string.IsNullOrEmpty(profile.customDefName))
            {
                Log.Error("[Lilly Multi Storyteller] Cannot restore a storyteller clone: profile or Def name is missing.");
                return false;
            }

            StorytellerDef clone = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (clone != null)
            {
                if (registered.Contains(profile.customDefName))
                    return true;

                Log.Error("[Lilly Multi Storyteller] Cannot restore saved clone because its Def name is already occupied " +
                    "by an untracked Def: " + profile.customDefName);
                return false;
            }

            bool staleMarker = registered.Remove(profile.customDefName);
            Log.Warning("[Lilly Multi Storyteller] Saved storyteller clone is missing; retrying registration. Source=" +
                profile.sourceDefName + ", Clone=" + profile.customDefName +
                (staleMarker ? " (stale registration marker removed)." : "."));

            bool registrationSucceeded;
            try
            {
                registrationSucceeded = Register(profile);
            }
            catch (Exception ex)
            {
                Log.Error("[Lilly Multi Storyteller] Exception while restoring saved storyteller clone. Source=" +
                    profile.sourceDefName + ", Clone=" + profile.customDefName + ": " + ex);
                return false;
            }

            if (!registrationSucceeded)
            {
                Log.Error("[Lilly Multi Storyteller] Failed to restore saved storyteller clone. Source=" +
                    profile.sourceDefName + ", Clone=" + profile.customDefName +
                    ". Check the preceding registration log for the cause.");
                return false;
            }

            clone = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (clone == null)
            {
                registered.Remove(profile.customDefName);
                Log.Error("[Lilly Multi Storyteller] Registration returned success but the clone is still absent: " +
                    profile.customDefName);
                return false;
            }

            Log.Message("[Lilly Multi Storyteller] Restored saved storyteller clone: " + profile.customDefName);
            return true;
        }

        public static void ApplyProfileMetadata(StorytellerDef def, MultiStorytellerProfile profile)
        {
            if (def == null || profile == null) return;
            def.label = string.IsNullOrEmpty(profile.label) ? def.label : profile.label;
            def.description = string.IsNullOrEmpty(profile.description) ? def.description : profile.description;
            def.listVisible = profile.visible;
            def.ClearCachedData();
        }

        public static bool IsRegistered(string defName) { return registered.Contains(defName); }

        public static void SaveFieldOverride(MultiStorytellerProfile profile, string path, string value)
        {
            if (profile == null || string.IsNullOrEmpty(path)) return;
            if (profile.fieldOverrides == null) profile.fieldOverrides = new List<StorytellerFieldOverride>();
            StorytellerFieldOverride item = profile.fieldOverrides.Find(x => x != null && x.path == path);
            if (item == null) profile.fieldOverrides.Add(new StorytellerFieldOverride(path, value));
            else item.value = value;
            StorytellerDef clone = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (clone != null) TryApplyOverride(clone, path, value);
        }


        public static bool Unregister(MultiStorytellerProfile profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.customDefName))
                return false;

            StorytellerDef clone = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (clone != null)
            {
                MethodInfo remove = typeof(DefDatabase<StorytellerDef>).GetMethod(
                    "Remove",
                    BindingFlags.NonPublic | BindingFlags.Static,
                    null,
                    new Type[] { typeof(StorytellerDef) },
                    null);
                if (remove == null)
                {
                    Log.Warning("[Lilly Multi Storyteller] DefDatabase.Remove is unavailable.");
                    return false;
                }

                try
                {
                    clone.ClearCachedData();
                    remove.Invoke(null, new object[] { clone });
                }
                catch (Exception ex)
                {
                    Log.Warning("[Lilly Multi Storyteller] Could not unregister custom storyteller: " + ex.Message);
                    return false;
                }
            }

            registered.Remove(profile.customDefName);
            return true;
        }

        public static List<Type> GetAvailableComponentTypes()
        {
            if (availableComponentTypes != null)
                return new List<Type>(availableComponentTypes);

            List<Type> result = new List<Type>();
            foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types;
                }
                catch
                {
                    continue;
                }

                if (types == null)
                    continue;

                foreach (Type type in types)
                {
                    if (type == null || type == typeof(StorytellerCompProperties) ||
                        type.IsAbstract || type.ContainsGenericParameters ||
                        !typeof(StorytellerCompProperties).IsAssignableFrom(type) ||
                        type.GetConstructor(Type.EmptyTypes) == null)
                        continue;

                    StorytellerCompProperties probe;
                    try
                    {
                        probe = (StorytellerCompProperties)Activator.CreateInstance(type);
                    }
                    catch
                    {
                        continue;
                    }

                    if (probe.compClass == null ||
                        !typeof(StorytellerComp).IsAssignableFrom(probe.compClass) ||
                        probe.compClass.IsAbstract ||
                        probe.compClass.GetConstructor(Type.EmptyTypes) == null)
                        continue;

                    result.Add(type);
                }
            }

            result.Sort(delegate(Type a, Type b)
            {
                return string.Compare(GetComponentDisplayName(a), GetComponentDisplayName(b),
                    StringComparison.OrdinalIgnoreCase);
            });
            availableComponentTypes = result;
            return new List<Type>(availableComponentTypes);
        }

        public static string GetComponentDisplayName(Type type)
        {
            if (type == null)
                return "알 수 없는 컴포넌트";

            string name = type.Name;
            const string prefix = "StorytellerCompProperties_";
            if (name.StartsWith(prefix, StringComparison.Ordinal))
                name = name.Substring(prefix.Length);
            else if (name.StartsWith("StorytellerCompProperties", StringComparison.Ordinal))
                name = name.Substring("StorytellerCompProperties".Length).TrimStart('_');

            return string.Join(" ", name.Split(new char[] { '_' }, StringSplitOptions.RemoveEmptyEntries));
        }

        public static bool AddComponent(MultiStorytellerProfile profile, Type propertiesType)
        {
            if (profile == null || propertiesType == null ||
                !typeof(StorytellerCompProperties).IsAssignableFrom(propertiesType) ||
                propertiesType.IsAbstract || propertiesType.GetConstructor(Type.EmptyTypes) == null)
                return false;

            StorytellerDef clone = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (clone == null)
                return false;

            StorytellerCompProperties properties;
            try
            {
                properties = (StorytellerCompProperties)Activator.CreateInstance(propertiesType);
            }
            catch (Exception ex)
            {
                Log.Warning("[Lilly Multi Storyteller] Could not create component " + propertiesType.FullName + ": " + ex.Message);
                return false;
            }

            if (properties.compClass == null ||
                !typeof(StorytellerComp).IsAssignableFrom(properties.compClass) ||
                properties.compClass.IsAbstract ||
                properties.compClass.GetConstructor(Type.EmptyTypes) == null)
                return false;

            EnsureComponentLayout(profile, clone);
            if (clone.comps == null)
                clone.comps = new List<StorytellerCompProperties>();

            clone.comps.Add(properties);
            profile.componentLayout.Add(new StorytellerComponentEntry(-1, propertiesType.AssemblyQualifiedName));
            clone.ClearCachedData();
            return true;
        }

        public static bool RemoveComponent(MultiStorytellerProfile profile, int index)
        {
            StorytellerDef clone = profile == null
                ? null
                : DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (clone == null || clone.comps == null || index < 0 || index >= clone.comps.Count)
                return false;

            EnsureComponentLayout(profile, clone);
            clone.comps.RemoveAt(index);
            profile.componentLayout.RemoveAt(index);

            Dictionary<int, int> indexMap = new Dictionary<int, int>();
            for (int oldIndex = 0; oldIndex < profile.componentLayout.Count + 1; oldIndex++)
                if (oldIndex != index)
                    indexMap[oldIndex] = oldIndex < index ? oldIndex : oldIndex - 1;

            RebaseComponentOverrides(profile, indexMap);
            clone.ClearCachedData();
            return true;
        }

        public static bool MoveComponent(MultiStorytellerProfile profile, int fromIndex, int toIndex)
        {
            StorytellerDef clone = profile == null
                ? null
                : DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (clone == null || clone.comps == null ||
                fromIndex < 0 || fromIndex >= clone.comps.Count ||
                toIndex < 0 || toIndex >= clone.comps.Count || fromIndex == toIndex)
                return false;

            EnsureComponentLayout(profile, clone);
            StorytellerCompProperties properties = clone.comps[fromIndex];
            clone.comps.RemoveAt(fromIndex);
            clone.comps.Insert(toIndex, properties);

            StorytellerComponentEntry entry = profile.componentLayout[fromIndex];
            profile.componentLayout.RemoveAt(fromIndex);
            profile.componentLayout.Insert(toIndex, entry);

            Dictionary<int, int> indexMap = new Dictionary<int, int>();
            for (int oldIndex = 0; oldIndex < clone.comps.Count; oldIndex++)
            {
                int newIndex = oldIndex;
                if (fromIndex < toIndex)
                {
                    if (oldIndex == fromIndex) newIndex = toIndex;
                    else if (oldIndex > fromIndex && oldIndex <= toIndex) newIndex = oldIndex - 1;
                }
                else
                {
                    if (oldIndex == fromIndex) newIndex = toIndex;
                    else if (oldIndex >= toIndex && oldIndex < fromIndex) newIndex = oldIndex + 1;
                }
                indexMap[oldIndex] = newIndex;
            }

            RebaseComponentOverrides(profile, indexMap);
            clone.ClearCachedData();
            return true;
        }

        private static void EnsureComponentLayout(MultiStorytellerProfile profile, StorytellerDef clone)
        {
            if (profile.hasCustomComponentLayout)
            {
                if (profile.componentLayout == null)
                    profile.componentLayout = new List<StorytellerComponentEntry>();
                return;
            }

            profile.componentLayout = new List<StorytellerComponentEntry>();
            if (clone.comps != null)
            {
                for (int i = 0; i < clone.comps.Count; i++)
                    profile.componentLayout.Add(new StorytellerComponentEntry(i));
            }
            profile.hasCustomComponentLayout = true;
        }

        private static void ApplyComponentLayout(StorytellerDef clone, MultiStorytellerProfile profile)
        {
            if (clone == null || profile == null || !profile.hasCustomComponentLayout)
                return;

            List<StorytellerCompProperties> original = clone.comps ?? new List<StorytellerCompProperties>();
            List<StorytellerCompProperties> reordered = new List<StorytellerCompProperties>();
            if (profile.componentLayout != null)
            {
                foreach (StorytellerComponentEntry entry in profile.componentLayout)
                {
                    if (entry == null)
                        continue;

                    if (entry.sourceIndex >= 0)
                    {
                        if (entry.sourceIndex < original.Count)
                            reordered.Add(original[entry.sourceIndex]);
                        else
                            Log.Warning("[Lilly Multi Storyteller] A saved component index no longer exists in " + profile.sourceDefName);
                        continue;
                    }

                    Type type = ResolveComponentType(entry.typeName);
                    StorytellerCompProperties added = CreateComponentProperties(type);
                    if (added != null)
                        reordered.Add(added);
                    else
                        Log.Warning("[Lilly Multi Storyteller] Could not restore saved component type: " + entry.typeName);
                }
            }

            clone.comps = reordered;
        }

        private static Type ResolveComponentType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return null;

            Type type = Type.GetType(typeName, false);
            if (type != null)
                return type;

            string fullName = typeName.Split(',')[0].Trim();
            foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(fullName, false);
                if (type != null)
                    return type;
            }

            return null;
        }

        private static StorytellerCompProperties CreateComponentProperties(Type type)
        {
            if (type == null || !typeof(StorytellerCompProperties).IsAssignableFrom(type) ||
                type.IsAbstract || type.GetConstructor(Type.EmptyTypes) == null)
                return null;

            try
            {
                StorytellerCompProperties properties = (StorytellerCompProperties)Activator.CreateInstance(type);
                if (properties.compClass == null ||
                    !typeof(StorytellerComp).IsAssignableFrom(properties.compClass) ||
                    properties.compClass.IsAbstract ||
                    properties.compClass.GetConstructor(Type.EmptyTypes) == null)
                    return null;
                return properties;
            }
            catch
            {
                return null;
            }
        }

        private static void RebaseComponentOverrides(
            MultiStorytellerProfile profile, Dictionary<int, int> indexMap)
        {
            if (profile.fieldOverrides == null)
                return;

            for (int i = profile.fieldOverrides.Count - 1; i >= 0; i--)
            {
                StorytellerFieldOverride item = profile.fieldOverrides[i];
                if (item == null || string.IsNullOrEmpty(item.path) ||
                    !item.path.StartsWith("comp:", StringComparison.Ordinal))
                    continue;

                string[] parts = item.path.Split(':');
                int oldIndex;
                if (parts.Length != 3 || !int.TryParse(parts[1], out oldIndex))
                    continue;

                int newIndex;
                if (!indexMap.TryGetValue(oldIndex, out newIndex))
                {
                    profile.fieldOverrides.RemoveAt(i);
                    continue;
                }

                item.path = "comp:" + newIndex + ":" + parts[2];
            }
        }

        private static void ApplyOverrides(StorytellerDef clone, MultiStorytellerProfile profile)
        {
            if (profile.fieldOverrides == null) return;
            foreach (StorytellerFieldOverride item in profile.fieldOverrides)
                if (item != null) TryApplyOverride(clone, item.path, item.value);
        }

        private static bool TryApplyOverride(StorytellerDef clone, string path, string value)
        {
            if (clone == null || string.IsNullOrEmpty(path)) return false;
            try
            {
                FieldInfo field;
                object target;
                if (path.StartsWith("def:", StringComparison.Ordinal))
                {
                    field = FindField(typeof(StorytellerDef), path.Substring(4));
                    target = clone;
                }
                else if (path.StartsWith("comp:", StringComparison.Ordinal))
                {
                    string[] parts = path.Split(':');
                    int index;
                    if (parts.Length != 3 || !int.TryParse(parts[1], out index) || index < 0 || index >= clone.comps.Count) return false;
                    target = clone.comps[index];
                    field = FindField(target.GetType(), parts[2]);
                }
                else return false;
                if (field == null || field.IsInitOnly || field.IsStatic) return false;
                object parsed = ParseValue(field.FieldType, value);
                if (parsed == InvalidValue) return false;
                field.SetValue(target, parsed);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[Lilly Multi Storyteller] Could not apply field override '" + path + "': " + ex.Message);
                return false;
            }
        }

        private static readonly object InvalidValue = new object();

        private static object ParseValue(Type type, string value)
        {
            if (type == typeof(string)) return value ?? string.Empty;
            if (type == typeof(bool)) { bool b; return bool.TryParse(value, out b) ? (object)b : InvalidValue; }
            if (type == typeof(int)) { int n; return int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n) ? (object)n : InvalidValue; }
            if (type == typeof(float)) { float n; return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) ? (object)n : InvalidValue; }
            if (type == typeof(double)) { double n; return double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) ? (object)n : InvalidValue; }
            if (type == typeof(long)) { long n; return long.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n) ? (object)n : InvalidValue; }
            if (type.IsEnum) return Enum.Parse(type, value, true);
            if (typeof(Def).IsAssignableFrom(type))
            {
                if (string.IsNullOrEmpty(value)) return null;
                MethodInfo method = typeof(DefDatabase<>).MakeGenericType(type).GetMethod("GetNamedSilentFail", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
                if (method == null) return InvalidValue;
                object resolved = method.Invoke(null, new object[] { value });
                return resolved == null ? InvalidValue : resolved;
            }
            return InvalidValue;
        }

        public static FieldInfo FindField(Type type, string name)
        {
            for (Type current = type; current != null && current != typeof(object); current = current.BaseType)
            {
                FieldInfo field = current.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            return null;
        }
    }

    internal static class DeepCloneUtility
    {
        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        public static T Clone<T>(T source)
        {
            return (T)CloneObject(source, new Dictionary<object, object>(ReferenceComparer.Instance), true);
        }

        private static object CloneObject(object source, Dictionary<object, object> visited, bool root = false)
        {
            if (source == null) return null;
            Type type = source.GetType();
            if (type.IsValueType || type.IsPrimitive || type.IsEnum || type == typeof(string) ||
                source is Type || source is Delegate || (source is Def && !root) ||
                source is ModContentPack || source is UnityEngine.Object)
                return source;
            if (visited.TryGetValue(source, out object cached)) return cached;

            if (type.IsArray)
            {
                Array original = (Array)source;
                Array copy = (Array)original.Clone();
                visited[source] = copy;
                for (int i = 0; i < original.Length; i++)
                    copy.SetValue(CloneObject(original.GetValue(i), visited), i);
                return copy;
            }

            if (source is IList sourceList)
            {
                try
                {
                    IList listCopy = (IList)Activator.CreateInstance(type);
                    visited[source] = listCopy;
                    foreach (object item in sourceList)
                        listCopy.Add(CloneObject(item, visited));
                    return listCopy;
                }
                catch
                {
                    // Fall through to memberwise cloning for collections without a public empty constructor.
                }
            }

            object clone = MemberwiseCloneMethod.Invoke(source, null);
            visited[source] = clone;
            for (Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo[] fields = current.GetFields(BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                foreach (FieldInfo field in fields)
                {
                    if (field.IsStatic || Attribute.IsDefined(field, typeof(NonSerializedAttribute), true) || field.FieldType.IsPointer ||
                        Attribute.IsDefined(field, typeof(UnsavedAttribute), true))
                        continue;
                    try
                    {
                        object value = field.GetValue(source);
                        object copied = CloneObject(value, visited);
                        if (!ReferenceEquals(value, copied)) field.SetValue(clone, copied);
                    }
                    catch
                    {
                        // Keep the original field value if reflection cannot assign it.
                    }
                }
            }
            return clone;
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object x, object y) { return ReferenceEquals(x, y); }
            public int GetHashCode(object obj) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj); }
        }
    }
}
