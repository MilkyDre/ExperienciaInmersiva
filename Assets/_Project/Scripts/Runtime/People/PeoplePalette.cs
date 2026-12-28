using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>Paletas de las personas de relleno (los índices vienen de PersonLook en Core). Tonos naturales, sin caricaturas.</summary>
    public static class PeoplePalette
    {
        public static readonly Color[] Skin =
        {
            new Color32(0xF1, 0xC8, 0xA5, 255), new Color32(0xE0, 0xAC, 0x82, 255), new Color32(0xC6, 0x8E, 0x62, 255),
            new Color32(0xA2, 0x6C, 0x45, 255), new Color32(0x7A, 0x4E, 0x31, 255), new Color32(0x56, 0x37, 0x25, 255),
        };
        public static readonly Color[] Hair =
        {
            new Color32(0x1B, 0x14, 0x10, 255), new Color32(0x3B, 0x26, 0x18, 255), new Color32(0x6A, 0x45, 0x25, 255),
            new Color32(0xA8, 0x7A, 0x3E, 255), new Color32(0x8E, 0x3B, 0x22, 255), new Color32(0xB8, 0xB4, 0xAA, 255),
        };
        public static readonly Color[] Shirt =
        {
            new Color32(0xD8, 0x4B, 0x4B, 255), new Color32(0x2F, 0x7F, 0xC8, 255), new Color32(0xE8, 0xB2, 0x2E, 255), new Color32(0x3E, 0xA2, 0x6B, 255),
            new Color32(0x8E, 0x5B, 0xC4, 255), new Color32(0xEA, 0x7E, 0x2E, 255), new Color32(0x38, 0xB2, 0xB8, 255), new Color32(0xE9, 0xE4, 0xDA, 255),
        };
        public static readonly Color[] Pants =
        {
            new Color32(0x2B, 0x35, 0x52, 255), new Color32(0x4A, 0x4F, 0x57, 255), new Color32(0x6E, 0x58, 0x3F, 255),
            new Color32(0x1F, 0x1F, 0x24, 255), new Color32(0x4F, 0x6B, 0x8E, 255),
        };
    }
}
