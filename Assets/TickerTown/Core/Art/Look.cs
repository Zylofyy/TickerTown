using System;
using System.Collections.Generic;

namespace TickerTown
{
    public enum Expr { Neutral, Happy, Sad, Angry, Surprised, Smug }

    public static class HairStyle
    {
        public const int Short = 0, SidePart = 1, Long = 2, Bun = 3, Bald = 4, Bob = 5, Ponytail = 6, Curly = 7, Slick = 8, Spiky = 9, Buzz = 10;
        public const int Count = 11;
    }

    public static class Outfit
    {
        public const int Suit = 0, Sweater = 1, Hoodie = 2, Blouse = 3, LabCoat = 4, Apron = 5, TShirt = 6, Vest = 7, Turtleneck = 8, Blazer = 9;
        public const int Count = 10;
    }

    public static class Accessory
    {
        public const int None = 0, Earrings = 1, Cap = 2, Headband = 3, Headphones = 4;
    }

    /// <summary>Resting brow shape.</summary>
    public static class BrowStyle
    {
        public const int Normal = 0, Thick = 1, Arched = 2, Stern = 3, Worried = 4, Cocked = 5, Thin = 6;
        public const int Count = 7;
    }

    /// <summary>Nose shape; in the 3/4-view figures the longer noses break the line of the cheek.</summary>
    public static class NoseStyle
    {
        public const int Small = 0, Button = 1, Straight = 2, Big = 3, Upturned = 4;
        public const int Count = 5;
    }

    /// <summary>Resting mouth (the portrait's neutral expression and the figure's face).</summary>
    public static class MouthStyle
    {
        public const int Neutral = 0, Smile = 1, Grin = 2, Smirk = 3, Stern = 4, Frown = 5;
        public const int Count = 6;
    }

    /// <summary>Face marks and make-up, combined as flags.</summary>
    public static class FaceMark
    {
        public const int Freckles = 1, Mole = 2, Blush = 4, Lipstick = 8, Lashes = 16, Shadow = 32, Bags = 64, Laugh = 128;
    }

    /// <summary>Eye colours (0 is the plain dark default).</summary>
    public static class EyeColor
    {
        public const int Dark = 0, Brown = 1, Blue = 2, Green = 3, Gray = 4, Amber = 5;
        public static readonly uint[] Iris = { Pal.Ink, Pal.Hex(0x5a3a26), Pal.Hex(0x3d78b8), Pal.Hex(0x3d8556), Pal.Hex(0x6f7d94), Pal.Hex(0x8a5f2a) };
    }

    /// <summary>Appearance spec used to generate a character's portrait and standing sprite.</summary>
    public sealed class Look
    {
        public int Skin, Hair, HairColor, Face, Eyes, Beard, Glasses, Outfit, Accessory, Age;
        public bool Skirt;
        public uint Cloth = Pal.Slate, Cloth2 = Pal.White, Pants = Pal.Navy, Bg = Pal.DeepBlue;
        // face character: Face is the head shape (0 round, 1 narrow, 2 square jaw), Eyes the eye shape (0 plain, 1 big, 2 narrow)
        public int Brow, Nose, Mouth, Marks, Iris;
        public uint Lip = Pal.DarkRed;               // lipstick colour, with FaceMark.Lipstick
        public int Mole;                             // where the mole sits (0..2), with FaceMark.Mole

        public bool Has(int mark) => (Marks & mark) != 0;

        public static readonly uint[] SkinBase = { Pal.Skin, Pal.Tan, Pal.Brown, Pal.DarkBrown, Pal.Beige };
        public static readonly uint[] SkinShade = { Pal.SkinShade, Pal.Brown, Pal.DarkBrown, Pal.Umber, Pal.Tan };
        public static readonly uint[] SkinLine = { Pal.DarkBrown, Pal.DarkBrown, Pal.Umber, Pal.Ink, Pal.Brown };

        public static readonly uint[] HairBase = { Pal.Navy, Pal.Umber, Pal.DarkBrown, Pal.Rust, Pal.Gold, Pal.Silver, Pal.White, Pal.Salmon, Pal.Blue, Pal.Copper, Pal.Pink };
        public static readonly uint[] HairShadeC = { Pal.Ink, Pal.Ink, Pal.Umber, Pal.DarkBrown, Pal.Copper, Pal.Gray, Pal.Silver, Pal.Pink, Pal.DeepBlue, Pal.Rust, Pal.Plum };
        public static readonly uint[] HairHi = { Pal.Slate, Pal.DarkBrown, Pal.Brown, Pal.Copper, Pal.Yellow, Pal.White, Pal.White, Pal.Hex(0xfaa0a3), Pal.Cyan, Pal.Gold, Pal.Salmon };
        public const int HairColorCount = 11;

        string key;

        /// <summary>Cache key for generated sprites. Looks are treated as immutable once created.</summary>
        public string Key()
        {
            if (key != null) return key;
            return key = Skin + "," + Hair + "," + HairColor + "," + Face + "," + Eyes + "," + Beard + "," + Glasses + "," + Outfit + "," + Accessory + "," + Age + "," + (Skirt ? 1 : 0)
                + "," + Cloth + "," + Cloth2 + "," + Pants + "," + Brow + "," + Nose + "," + Mouth + "," + Marks + "," + Iris + "," + Lip + "," + Mole;
        }

        public JNode ToJson()
        {
            var a = JNode.NewArr();
            foreach (var v in new long[] { Skin, Hair, HairColor, Face, Eyes, Beard, Glasses, Outfit, Accessory, Age, Skirt ? 1 : 0, Cloth, Cloth2, Pants, Bg,
                                           Brow, Nose, Mouth, Marks, Iris, Lip, Mole }) a.Add(JNode.Of(v));
            return a;
        }

        public static Look FromJson(JNode a)
        {
            var l = new Look
            {
                Skin = a[0].I(), Hair = a[1].I(), HairColor = a[2].I(), Face = a[3].I(), Eyes = a[4].I(), Beard = a[5].I(), Glasses = a[6].I(),
                Outfit = a[7].I(), Accessory = a[8].I(), Age = a[9].I(), Skirt = a[10].I() == 1,
                Cloth = (uint)a[11].L(), Cloth2 = (uint)a[12].L(), Pants = (uint)a[13].L(), Bg = (uint)a[14].L()
            };
            if (a.Count > 21)
            {
                l.Brow = a[15].I(); l.Nose = a[16].I(); l.Mouth = a[17].I(); l.Marks = a[18].I(); l.Iris = a[19].I(); l.Lip = (uint)a[20].L(); l.Mole = a[21].I();
            }
            else l.RandomFace(new Rng(Rng.Hash(l.Key())));     // saved before faces had features: give them some, the same every load
            l.key = null;
            return l;
        }

        static readonly uint[] ClothChoices = { Pal.Slate, Pal.Navy, Pal.DeepBlue, Pal.Blue, Pal.Green, Pal.Forest, Pal.Rust, Pal.DarkRed, Pal.Plum, Pal.Pink, Pal.Gold, Pal.Steel, Pal.Teal, Pal.Brown, Pal.Orange, Pal.Gray };
        static readonly uint[] BgChoices = { Pal.DeepBlue, Pal.Teal, Pal.Plum, Pal.Forest, Pal.Slate, Pal.DarkBrown, Pal.Steel };

        public static Look Random(Rng r)
        {
            var l = new Look
            {
                Skin = r.Range(0, 5),
                Hair = r.Range(0, HairStyle.Count),
                Face = r.Range(0, 3),
                Eyes = r.Range(0, 3),
                Glasses = r.Chance(0.25) ? r.Range(1, 3) : 0,
                Outfit = r.Pick(new[] { TickerTown.Outfit.Suit, TickerTown.Outfit.Sweater, TickerTown.Outfit.Hoodie, TickerTown.Outfit.Blouse, TickerTown.Outfit.TShirt, TickerTown.Outfit.Turtleneck, TickerTown.Outfit.Blazer, TickerTown.Outfit.Vest }),
                Age = r.Chance(0.15) ? 2 : r.Range(0, 2),
                Cloth = r.Pick(ClothChoices),
                Cloth2 = r.Chance(0.5) ? Pal.White : r.Pick(ClothChoices),
                Pants = r.Pick(new[] { Pal.Navy, Pal.Ink, Pal.DeepBlue, Pal.Umber, Pal.Slate, Pal.Steel }),
                Bg = r.Pick(BgChoices),
            };
            l.HairColor = l.Age == 2 ? (r.Chance(0.6) ? 5 : 6) : r.Pick(new[] { 0, 0, 1, 1, 2, 2, 3, 4, 9, r.Range(0, HairColorCount) });
            l.Beard = (l.Hair != HairStyle.Long && l.Hair != HairStyle.Bun && l.Hair != HairStyle.Ponytail && r.Chance(0.3)) ? r.Range(1, 4) : 0;
            l.Skirt = (l.Outfit == TickerTown.Outfit.Blouse || l.Outfit == TickerTown.Outfit.Blazer) && r.Chance(0.5);
            l.Accessory = r.Chance(0.15) ? r.Pick(new[] { TickerTown.Accessory.Earrings, TickerTown.Accessory.Headband, TickerTown.Accessory.Earrings }) : 0;
            l.RandomFace(r);
            return l;
        }

        static readonly uint[] LipChoices = { Pal.DarkRed, Pal.Red, Pal.Plum, Pal.Pink, Pal.Salmon };

        /// <summary>Random brows, nose, mouth, eye colour and marks, so no two strangers share a face.</summary>
        public void RandomFace(Rng r)
        {
            Brow = r.Chance(0.4) ? BrowStyle.Normal : r.Range(1, BrowStyle.Count);
            Nose = r.Range(0, NoseStyle.Count);
            Mouth = r.Pick(new[] { MouthStyle.Neutral, MouthStyle.Neutral, MouthStyle.Smile, MouthStyle.Smile, MouthStyle.Grin, MouthStyle.Smirk, MouthStyle.Stern, MouthStyle.Frown });
            Iris = Skin <= 1 || Skin == 4 ? r.Pick(new[] { 0, 0, 1, 2, 3, 4, 5 }) : r.Chance(0.8) ? 0 : 1;
            Marks = 0;
            if (r.Chance(Skin <= 1 || Skin == 4 ? 0.2 : 0.08)) Marks |= FaceMark.Freckles;
            if (r.Chance(0.12)) { Marks |= FaceMark.Mole; Mole = r.Range(0, 3); }
            if (r.Chance(0.2)) Marks |= FaceMark.Blush;
            if (r.Chance(0.12)) Marks |= FaceMark.Bags;
            if (Age >= 1 && r.Chance(0.5)) Marks |= FaceMark.Laugh;
            if (Beard == 0 && r.Chance(0.3))
            {
                if (r.Chance(0.6)) { Marks |= FaceMark.Lipstick; Lip = r.Pick(LipChoices); }
                if (r.Chance(0.5)) Marks |= FaceMark.Lashes;
                if (r.Chance(0.2)) Marks |= FaceMark.Shadow;
            }
            key = null;
        }
    }
}
