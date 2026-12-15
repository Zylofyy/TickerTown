using System;
using System.Collections.Generic;
using Xunit;

namespace TickerTown.Tests
{
    public class FaceTests
    {
        static string FaceOf(Look l) => l.Face + "/" + l.Eyes + "/" + l.Brow + "/" + l.Nose + "/" + l.Mouth + "/" + l.Marks + "/" + l.Iris + "/" + l.Beard;

        [Fact]
        public void EveryNamedCharacterHasTheirOwnFace()
        {
            var seen = new Dictionary<string, string>();
            foreach (var c in Characters.All)
            {
                string f = FaceOf(c.Look);
                Assert.False(seen.ContainsKey(f), c.Id + " has the same face as " + (seen.ContainsKey(f) ? seen[f] : ""));
                seen[f] = c.Id;
            }
        }

        [Fact]
        public void FaceTraitsSurviveSaveAndLoad()
        {
            var l = Characters.Get("rosa").Look;
            var back = Look.FromJson(JNode.Parse(l.ToJson().ToString()));
            Assert.Equal(l.Key(), back.Key());
            Assert.True(back.Has(FaceMark.Lipstick));
            Assert.Equal(BrowStyle.Arched, back.Brow);
        }

        [Fact]
        public void LooksSavedBeforeFacesGetAStableFace()
        {
            // the 15-number format written by earlier versions
            var old = JNode.Parse("[1,2,1,1,1,0,0,5,1,0,0,4278190080,4294967295,4278190080,4278190080]");
            var a = Look.FromJson(old);
            var b = Look.FromJson(old);
            Assert.Equal(a.Key(), b.Key());
            Assert.Equal(FaceOf(a), FaceOf(b));
        }

        [Fact]
        public void FaceTraitsChangeTheFigure()
        {
            var plain = new Look { Skin = 0, Hair = HairStyle.Short, Outfit = Outfit.Suit };
            var sprite = Figures.Get(plain, 64, true, Figures.Idle);
            foreach (var change in new Action<Look>[]
            {
                l => l.Brow = BrowStyle.Arched, l => l.Nose = NoseStyle.Big, l => l.Mouth = MouthStyle.Grin,
                l => l.Marks = FaceMark.Freckles, l => l.Iris = EyeColor.Blue, l => l.Face = 2,
            })
            {
                var l = new Look { Skin = 0, Hair = HairStyle.Short, Outfit = Outfit.Suit };
                change(l);
                var other = Figures.Get(l, 64, true, Figures.Idle);
                bool differs = other.W != sprite.W;
                for (int i = 0; !differs && i < sprite.Px.Length; i++) differs = sprite.Px[i] != other.Px[i];
                Assert.True(differs);
            }
        }
    }
}
