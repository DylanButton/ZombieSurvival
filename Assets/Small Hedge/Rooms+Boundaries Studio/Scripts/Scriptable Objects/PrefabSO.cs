//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Scriptable object for holding prefab data
using System;
using UnityEngine;

namespace SmallHedge.Boundaries
{
    [CreateAssetMenu(fileName = "Prefab Template", menuName = "Rooms+Boundaries/Prefabs"), Serializable]
    public class PrefabSO : ScriptableObject
    {
        public PrefabInstance[] Prefabs;
        public PrefabInstance DefaultSettings;
        public bool ShowSettings = false;
        public void ResetToDefaults()
        {

            for (int i = 0; i < Prefabs.Length; i++)
            {
                if(DefaultSettings.UnlockObj)
                    Prefabs[i].Obj = DefaultSettings.Obj;
                if (DefaultSettings.UnlockRotation)
                {
                    Prefabs[i].RotationType = DefaultSettings.RotationType;
                    Prefabs[i].MinRotation = DefaultSettings.MinRotation;
                    Prefabs[i].MaxRotation = DefaultSettings.MaxRotation;
                }
                if (DefaultSettings.UnlockScale)
                {
                    Prefabs[i].ScaleType = DefaultSettings.ScaleType;
                    Prefabs[i].MinScale = DefaultSettings.MinScale;
                    Prefabs[i].MaxScale = DefaultSettings.MaxScale;
                    Prefabs[i].Volume = DefaultSettings.Volume;
                    Prefabs[i].ConsistantVolume = DefaultSettings.ConsistantVolume;
                }
                if(DefaultSettings.UnlockHeightOffset)
                    Prefabs[i].HeightOffset = DefaultSettings.HeightOffset;
                if (DefaultSettings.UnlockMinDistance)
                    Prefabs[i].minDistance = DefaultSettings.minDistance;
            }
        }
        public void ResetDefaults()
        {
            DefaultSettings.UnlockObj = true;
            DefaultSettings.UnlockRotation = true;
            DefaultSettings.UnlockScale = true;
            DefaultSettings.UnlockHeightOffset = true;
            DefaultSettings.UnlockMinDistance = true;
            DefaultSettings.Obj = null;
            DefaultSettings.RotationType = PrefabRotation.NONE;
            DefaultSettings.MinRotation = 0;
            DefaultSettings.MaxRotation = 0;
            DefaultSettings.ScaleType = PrefabScale.NONE;
            DefaultSettings.MinScale = Vector3.zero;
            DefaultSettings.MaxScale = Vector3.zero;
            DefaultSettings.Volume = 0;
            DefaultSettings.ConsistantVolume = false;
            DefaultSettings.HeightOffset = 0;
            DefaultSettings.minDistance = 0;
        }
    }
}