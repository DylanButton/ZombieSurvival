//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Custom property drawer for PrefabInstance objects in the inspector
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static SmallHedge.Boundaries.MathHelper;

namespace SmallHedge.Boundaries
{
    [CustomPropertyDrawer(typeof(PrefabInstance))]
    public class PrefabInstanceEditor : PropertyDrawer
    {
        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 85;

#if UNITY_2022_1_OR_NEWER
            PrefabInstance instance = (PrefabInstance)property.boxedValue;
#else
            PrefabInstance instance = (PrefabInstance)fieldInfo.GetValue(property.serializedObject.targetObject);
#endif

            float rectX = rect.x;
            float rectWidth = rect.width;
            rect.height = EditorGUIUtility.singleLineHeight;

            if (instance.Obj)
            {
                EditorGUI.LabelField(rect, instance.Obj.name, EditorExtension.GetBold());
                UpdateRect();
            }

            if (TestLock(ref instance.UnlockObj, "Prefab"))
                instance.Obj = EditorGUI.ObjectField(rect, "Prefab", instance.Obj, typeof(GameObject), false) as GameObject;

            if (!instance.DoLock && !instance.Obj)
                return;

            UpdateRect();
            if (TestLock(ref instance.UnlockHeightOffset, "Height Offset"))
                instance.HeightOffset = EditorGUI.FloatField(rect, "Height Offset", instance.HeightOffset);

            UpdateRect();
            if (TestLock(ref instance.UnlockMinDistance, "Min Distance"))
            {
                if (instance.Obj && instance.Obj.TryGetComponent(out MeshFilter meshFilter))
                {
                    rect.width = 130;
                    instance.minDistance = Mathf.Max(0, EditorGUI.FloatField(rect, "Min Distance", instance.minDistance));
                    rect.x += rect.width;
                    rect.width = rectWidth - rect.width;

                    if (GUI.Button(rect, "Reset"))
                    {
                        Bounds bounds = meshFilter.sharedMesh.bounds;
                        float x = bounds.size.x;
                        float z = bounds.size.z;

                        if (instance.ScaleType != PrefabScale.NONE)
                        {
                            x *= instance.MaxScale.x;
                            z *= instance.MaxScale.z;
                        }

                        instance.minDistance = Mathf.Sqrt(x * x + z * z);
                    }

                    rect.width = rectWidth;
                }
                else
                {
                    instance.minDistance = Mathf.Max(0, EditorGUI.FloatField(rect, "Min Distance", instance.minDistance));
                }
            }

            UpdateRect();
            if (TestLock(ref instance.UnlockRotation, "Rotation Type"))
            {
                instance.RotationType = (PrefabRotation)EditorGUI.EnumPopup(rect, "Rotation Type", instance.RotationType);
                rect.y += EditorGUIUtility.singleLineHeight;

                if (instance.RotationType != PrefabRotation.NONE)
                {
                    instance.MinRotation = Mathf.Clamp(EditorGUI.FloatField(rect, "Min Rotation", instance.MinRotation), -180, 180);
                    rect.y += EditorGUIUtility.singleLineHeight;
                    instance.MaxRotation = Mathf.Clamp(EditorGUI.FloatField(rect, "Max Rotation", instance.MaxRotation), -180, 180);
                    UpdateRect();
                }
                else
                {
                    rect.x = rectX;
                }
            }
            else
            {
                UpdateRect();
            }

            if (TestLock(ref instance.UnlockScale, "Scale Type"))
            {
                instance.ScaleType = (PrefabScale)EditorGUI.EnumPopup(rect, "Scale Type", instance.ScaleType);
                rect.y += EditorGUIUtility.singleLineHeight;

                if (instance.ScaleType == PrefabScale.NONUNIFORM)
                {
                    EditorGUIUtility.labelWidth = 110;
                    instance.ConsistantVolume = EditorGUI.Toggle(rect, "Consistant Volume", instance.ConsistantVolume);
                    rect.y += EditorGUIUtility.singleLineHeight;
                    EditorGUIUtility.labelWidth = 85;

                    if (instance.ConsistantVolume)
                    {
                        instance.MinScale = PositiveVector3(EditorGUI.Vector3Field(rect, "Min Scale", instance.MinScale));
                        rect.y += EditorGUIUtility.singleLineHeight;
                        instance.Volume = Mathf.Max(EditorGUI.FloatField(rect, "Volume", instance.Volume), MultiplyVector3(instance.MinScale));
                        rect.y += EditorGUIUtility.singleLineHeight;

                        instance.MaxScale = CalculateMax(instance.MinScale, instance.Volume);
                        EditorGUI.HelpBox(rect, "Max: " + instance.MaxScale.ToString(), MessageType.Info);
                    }
                    else
                    {
                        instance.MinScale = EditorGUI.Vector3Field(rect, "Min Scale", instance.MinScale);
                        rect.y += EditorGUIUtility.singleLineHeight;
                        instance.MaxScale = EditorGUI.Vector3Field(rect, "Max Scale", instance.MaxScale);
                        rect.y += EditorGUIUtility.singleLineHeight;
                    }
                }
                else
                {
                    instance.ConsistantVolume = false;

                    if (instance.ScaleType == PrefabScale.UNIFORM)
                    {
                        instance.MinScale = GetUniformScale(EditorGUI.FloatField(rect, "Min Scale", instance.MinScale.x));
                        rect.y += EditorGUIUtility.singleLineHeight;
                        instance.MaxScale = GetUniformScale(EditorGUI.FloatField(rect, "Max Scale", instance.MaxScale.x));
                        rect.y += EditorGUIUtility.singleLineHeight;
                    }
                }
            }

#if UNITY_2022_1_OR_NEWER
            property.boxedValue = instance;
#else
            fieldInfo.SetValue(property.serializedObject.targetObject, instance);
            property.serializedObject.ApplyModifiedProperties();
#endif
            EditorGUIUtility.labelWidth = originalLabelWidth;

            bool TestLock(ref bool target, string name)
            {
                if (instance.DoLock)
                {
                    rect.width = 15;
                    target = EditorGUI.Toggle(rect, target);
                    rect.width = rectWidth;
                    rect.x += 15;

                    if (!target)
                        EditorGUI.LabelField(rect, name);

                    return target;
                }
                return true;
            }

            void UpdateRect()
            {
                rect.x = rectX;
                rect.y += EditorGUIUtility.singleLineHeight;
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
#if UNITY_2022_1_OR_NEWER
            PrefabInstance instance = (PrefabInstance)property.boxedValue;
#else
            PrefabInstance instance = (PrefabInstance)fieldInfo.GetValue(property.serializedObject.targetObject);
#endif

            if (!instance.DoLock && !instance.Obj)
                return EditorGUIUtility.singleLineHeight;

            float height = 5;

            if (instance.Obj)
                ++height;

            if (instance.RotationType != PrefabRotation.NONE && (!instance.DoLock || instance.UnlockRotation))
                height += 2;

            if (instance.ScaleType == PrefabScale.UNIFORM && (!instance.DoLock || instance.UnlockScale))
            {
                height += 2;
            }
            else if (instance.ScaleType == PrefabScale.NONUNIFORM && (!instance.DoLock || instance.UnlockScale))
            {
                height += 3;
                if (instance.ConsistantVolume)
                    ++height;
            }

            return height * EditorGUIUtility.singleLineHeight;
        }
    }
}
#endif