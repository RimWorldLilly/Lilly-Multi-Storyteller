using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.MultiStoryteller
{
    public sealed class Dialog_MultiStorytellerProfileEditor : Window
    {
        private readonly MultiStorytellerProfile profile;
        private readonly MultiSettings settings;
        private Vector2 scroll;
        private readonly Dictionary<string, string> drafts = new Dictionary<string, string>();
        private static readonly BindingFlags Flags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public Dialog_MultiStorytellerProfileEditor(MultiStorytellerProfile profile, MultiSettings settings)
        {
            this.profile = profile;
            this.settings = settings;
            doCloseButton = true;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
        }

        public override Vector2 InitialSize => new Vector2(900f, 720f);

        public override void DoWindowContents(Rect inRect)
        {
            StorytellerDef def = DefDatabase<StorytellerDef>.GetNamedSilentFail(profile.customDefName);
            if (def == null)
            {
                Widgets.Label(inRect, "복제된 StorytellerDef를 찾을 수 없습니다.");
                return;
            }

            Widgets.Label(new Rect(0f, 0f, 160f, 24f), "스토리텔러 설정 편집");
            Widgets.Label(new Rect(170f, 0f, 92f, 24f), "표시 이름");
            string editedLabel = Widgets.TextField(
                new Rect(266f, 0f, inRect.width - 266f, 24f), profile.label ?? string.Empty);
            if (editedLabel != profile.label && !string.IsNullOrWhiteSpace(editedLabel))
            {
                profile.label = editedLabel;
                MultiStorytellerDefManager.ApplyProfileMetadata(def, profile);
                settings.Write();
            }
            Widgets.Label(new Rect(0f, 25f, inRect.width, 22f),
                "원본: " + profile.sourceDefName + "   /   수정값은 프로필에 저장되며 게임 시작 시 다시 적용됩니다.");

            Rect outRect = new Rect(0f, 52f, inRect.width, inRect.height - 88f);
            float contentHeight = GetContentHeight(def);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, contentHeight);
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);

            float y = 0f;
            DrawSection(viewRect.width, ref y, "스토리텔러 기본 설정");
            DrawFields(def, typeof(StorytellerDef), "def:", viewRect.width, ref y);

            DrawComponentSectionHeader(viewRect.width, ref y);
            if (def.comps == null || def.comps.Count == 0)
            {
                Widgets.Label(new Rect(8f, y + 2f, viewRect.width - 16f, 24f),
                    "등록된 컴포넌트가 없습니다. '컴포넌트 추가'로 추가할 수 있습니다.");
                y += 28f;
            }
            else
            {
                for (int i = 0; i < def.comps.Count; i++)
                {
                    StorytellerCompProperties component = def.comps[i];
                    if (DrawComponentHeader(viewRect.width, ref y, component, i, def.comps.Count))
                    {
                        Widgets.EndScrollView();
                        return;
                    }

                    DrawFields(component, component.GetType(), "comp:" + i + ":", viewRect.width, ref y);
                }
            }

            Widgets.EndScrollView();
            Widgets.Label(new Rect(0f, inRect.height - 30f, inRect.width, 24f),
                "지원: bool / 정수 / 실수 / 문자열 / enum / Def 참조. 리스트·곡선·중첩 객체는 별도 편집이 필요합니다.");
        }

        private float GetContentHeight(StorytellerDef def)
        {
            float height = 64f + CountEditable(typeof(StorytellerDef)) * 34f + 34f;
            if (def.comps == null)
                return Mathf.Max(height, 180f);

            foreach (StorytellerCompProperties component in def.comps)
                height += 34f + CountEditable(component.GetType()) * 34f;

            return Mathf.Max(height, 180f);
        }

        private int CountEditable(Type type)
        {
            int count = 0;
            for (Type current = type; current != null && current != typeof(object) && current != typeof(Def);
                 current = current.BaseType)
            {
                foreach (FieldInfo field in current.GetFields(Flags))
                    if (IsEditable(field))
                        count++;
            }
            return count;
        }

        private void DrawSection(float width, ref float y, string title)
        {
            Rect rect = new Rect(0f, y, width, 28f);
            Widgets.DrawMenuSection(rect);
            Widgets.Label(new Rect(8f, y + 4f, width - 16f, 22f), title);
            y += 32f;
        }

        private void DrawComponentSectionHeader(float width, ref float y)
        {
            Rect rect = new Rect(0f, y, width, 28f);
            Widgets.DrawMenuSection(rect);
            Widgets.Label(new Rect(8f, y + 4f, width - 170f, 22f), "스토리텔러 컴포넌트");

            if (Widgets.ButtonText(new Rect(width - 154f, y + 2f, 146f, 24f), "컴포넌트 추가"))
            {
                Find.WindowStack.Add(new Dialog_MultiStorytellerComponentPicker(delegate(Type selectedType)
                {
                    if (!MultiStorytellerDefManager.AddComponent(profile, selectedType))
                    {
                        Messages.Message("선택한 컴포넌트를 추가할 수 없습니다.", MessageTypeDefOf.RejectInput, false);
                        return;
                    }

                    drafts.Clear();
                    settings.Write();
                }));
            }

            y += 32f;
        }

        private bool DrawComponentHeader(
            float width, ref float y, StorytellerCompProperties component, int index, int count)
        {
            Rect header = new Rect(0f, y, width, 28f);
            Widgets.DrawMenuSection(header);
            string title = "컴포넌트 " + (index + 1) + " — " +
                MultiStorytellerDefManager.GetComponentDisplayName(component.GetType());
            Widgets.Label(new Rect(8f, y + 4f, width - 230f, 22f), title);

            if (index > 0 && Widgets.ButtonText(new Rect(width - 218f, y + 2f, 58f, 24f), "위로"))
            {
                MultiStorytellerDefManager.MoveComponent(profile, index, index - 1);
                drafts.Clear();
                settings.Write();
                return true;
            }

            if (index < count - 1 && Widgets.ButtonText(new Rect(width - 154f, y + 2f, 58f, 24f), "아래로"))
            {
                MultiStorytellerDefManager.MoveComponent(profile, index, index + 1);
                drafts.Clear();
                settings.Write();
                return true;
            }

            if (Widgets.ButtonText(new Rect(width - 90f, y + 2f, 82f, 24f), "삭제"))
            {
                int capturedIndex = index;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "이 컴포넌트를 커스텀 스토리텔러에서 삭제하시겠습니까?",
                    delegate
                    {
                        MultiStorytellerDefManager.RemoveComponent(profile, capturedIndex);
                        drafts.Clear();
                        settings.Write();
                    }));
            }

            y += 32f;
            return false;
        }

        private void DrawFields(object target, Type type, string prefix, float width, ref float y)
        {
            for (Type current = type; current != null && current != typeof(object) && current != typeof(Def);
                 current = current.BaseType)
            {
                FieldInfo[] fields = current.GetFields(Flags);
                Array.Sort(fields, (a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));

                foreach (FieldInfo field in fields)
                {
                    if (!IsEditable(field))
                        continue;

                    string path = prefix + field.Name;
                    object raw = field.GetValue(target);
                    string value = Format(raw, field.FieldType);
                    if (!drafts.ContainsKey(path))
                        drafts[path] = value;

                    string shown = drafts[path];
                    Rect row = new Rect(4f, y, width - 8f, 30f);
                    Widgets.Label(new Rect(row.x, row.y + 3f, 260f, 24f), field.Name);

                    if (field.FieldType == typeof(bool))
                    {
                        bool currentValue = raw != null && (bool)raw;
                        Widgets.CheckboxLabeled(new Rect(row.x + 270f, row.y + 2f, 180f, 24f),
                            "활성", ref currentValue);
                        if (raw == null || currentValue != (bool)raw)
                            Save(path, currentValue.ToString());
                    }
                    else if (field.FieldType.IsEnum)
                    {
                        if (Widgets.ButtonText(new Rect(row.x + 270f, row.y + 2f, 260f, 24f), value))
                        {
                            List<FloatMenuOption> options = new List<FloatMenuOption>();
                            foreach (object option in Enum.GetValues(field.FieldType))
                            {
                                string selected = option.ToString();
                                options.Add(new FloatMenuOption(selected, delegate { Save(path, selected); }));
                            }
                            Find.WindowStack.Add(new FloatMenu(options));
                        }
                    }
                    else
                    {
                        string edited = Widgets.TextField(
                            new Rect(row.x + 270f, row.y + 2f, Mathf.Min(360f, width - 550f), 24f), shown);
                        if (edited != shown)
                        {
                            drafts[path] = edited;
                            if (IsValid(field.FieldType, edited))
                                Save(path, edited);
                        }

                        if (typeof(Def).IsAssignableFrom(field.FieldType))
                            Widgets.Label(new Rect(row.x + 640f, row.y + 3f, width - 650f, 22f), "Def 이름 입력");
                    }

                    y += 34f;
                }
            }
        }

        private bool IsEditable(FieldInfo field)
        {
            Type type = field.FieldType;
            if (field.IsStatic || field.IsInitOnly || Attribute.IsDefined(field, typeof(NonSerializedAttribute), true) ||
                Attribute.IsDefined(field, typeof(UnsavedAttribute), true))
                return false;

            if (field.Name == "compClass")
                return false;

            return type == typeof(bool) || type == typeof(int) || type == typeof(float) ||
                type == typeof(double) || type == typeof(long) || type == typeof(string) ||
                type.IsEnum || typeof(Def).IsAssignableFrom(type);
        }

        private string Format(object value, Type type)
        {
            if (value == null)
                return string.Empty;
            if (value is IFormattable formattable)
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            return value.ToString();
        }

        private bool IsValid(Type type, string value)
        {
            if (type == typeof(string))
                return true;

            if (typeof(Def).IsAssignableFrom(type))
            {
                if (string.IsNullOrEmpty(value))
                    return true;

                MethodInfo method = typeof(DefDatabase<>).MakeGenericType(type).GetMethod(
                    "GetNamedSilentFail", BindingFlags.Public | BindingFlags.Static, null,
                    new Type[] { typeof(string) }, null);
                return method != null && method.Invoke(null, new object[] { value }) != null;
            }

            if (type.IsEnum)
            {
                try { Enum.Parse(type, value, true); return true; }
                catch { return false; }
            }

            if (type == typeof(int)) { int number; return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number); }
            if (type == typeof(long)) { long number; return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number); }
            if (type == typeof(float)) { float number; return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number); }
            if (type == typeof(double)) { double number; return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number); }
            return type == typeof(bool);
        }

        private void Save(string path, string value)
        {
            MultiStorytellerDefManager.SaveFieldOverride(profile, path, value);
            settings.Write();
        }
    }

    public sealed class Dialog_MultiStorytellerComponentPicker : Window
    {
        private readonly Action<Type> onSelected;
        private Vector2 scroll;
        private string search = string.Empty;

        public Dialog_MultiStorytellerComponentPicker(Action<Type> onSelected)
        {
            this.onSelected = onSelected;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(620f, 600f);

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(0f, 0f, inRect.width, 26f), "추가할 스토리텔러 컴포넌트 선택");
            search = Widgets.TextField(new Rect(0f, 28f, inRect.width, 28f), search ?? string.Empty);

            List<Type> types = MultiStorytellerDefManager.GetAvailableComponentTypes();
            if (!string.IsNullOrEmpty(search))
            {
                types = types.FindAll(type =>
                    MultiStorytellerDefManager.GetComponentDisplayName(type)
                        .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    type.FullName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    type.Assembly.GetName().Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            Rect outRect = new Rect(0f, 60f, inRect.width, inRect.height - 60f);
            const float rowHeight = 36f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 18f,
                Mathf.Max(outRect.height, types.Count * rowHeight));

            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            if (types.Count == 0)
            {
                Widgets.Label(new Rect(8f, 8f, viewRect.width - 16f, 28f), "추가할 수 있는 컴포넌트가 없습니다.");
            }
            else
            {
                for (int i = 0; i < types.Count; i++)
                {
                    Type type = types[i];
                    Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight - 2f);
                    string label = MultiStorytellerDefManager.GetComponentDisplayName(type);

                    if (Widgets.ButtonText(new Rect(row.x, row.y, row.width - 170f, row.height), label))
                    {
                        onSelected?.Invoke(type);
                        Close();
                        break;
                    }

                    Widgets.Label(new Rect(row.x + row.width - 166f, row.y + 5f, 162f, 22f),
                        type.Assembly.GetName().Name);
                }
            }

            Widgets.EndScrollView();
        }
    }
}