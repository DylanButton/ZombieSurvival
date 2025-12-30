//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Base class providing helper methods for custom editor scripts
#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    public class EditorExtension : Editor
    {
        private const int TITLEFONTSIZE = 20;

        public static void CreateTitle(string title)
        {
            int prevFontSize = GUI.skin.label.fontSize;
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = TITLEFONTSIZE;

            if (EditorGUIUtility.currentViewWidth < 150)
                GUI.skin.label.fontSize = (int)(GUI.skin.label.fontSize * EditorGUIUtility.currentViewWidth / 150);

            GUILayout.Label(title);
            GUI.skin.label.fontStyle = FontStyle.Normal;
            GUI.skin.label.fontSize = prevFontSize;
        }

        public static void CheckGUIChanged(Action method)
        {
            if (GUI.changed)
                method();
        }

        public static void CreateButton(string title, string tooltip, Action method)
        {
            if (GUILayout.Button(Tooltip(title, tooltip)))
                method();
        }

        public static GUIContent Tooltip(string title, string tooltip)
        {
            return new GUIContent(title, tooltip);
        }

        public static GUIStyle GetBold()
        {
            GUIStyle style = new()
            {
                fontStyle = FontStyle.Bold
            };
            style.normal.textColor = Color.white;
            return style;
        }
    }
}
#endif