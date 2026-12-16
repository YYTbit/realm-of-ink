
using UnityEngine;

namespace RealmOfInk.NPR
{
    [CreateAssetMenu(fileName = "InkProfile", menuName = "RealmOfInk/NPR/Ink Profile")]
    public sealed class InkProfile : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Default";

        [Header("Color Mapping")]
        public Color lightColor = new Color(0.94f, 0.92f, 0.88f);
        public Color midColor = new Color(0.35f, 0.37f, 0.40f);
        public Color darkColor = new Color(0.08f, 0.09f, 0.11f);
        [Range(0, 1)] public float originalColorInfluence = 0.25f;

        [Header("Shading")]
        [Range(0, 1)] public float shadowStrength = 0.7f;
        [Range(0, 1)] public float inkContrast = 0.6f;

        [Header("Outline")]
        [Range(0, 1)] public float outlineStrength = 0.6f;
        public Color outlineColor = Color.black;
    }
}
