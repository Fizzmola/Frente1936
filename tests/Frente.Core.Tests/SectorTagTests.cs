using Xunit;

namespace Frente.Core.Tests
{
    public class SectorTagTests
    {
        private static Sector[] Make(params string[] names)
        {
            Sector[] all = new Sector[names.Length];
            for (int i = 0; i < names.Length; i++) all[i] = new Sector(names[i], 0, 0, 10);
            return all;
        }

        [Fact]
        public void SectorsWithTheSameInitialShowTwoLetters()
        {
            Sector[] all = Make("Estacion", "Plaza", "Era");
            Assert.Equal("ES", all[0].Tag(all));
            Assert.Equal("P", all[1].Tag(all));
            Assert.Equal("ER", all[2].Tag(all));
        }

        [Fact]
        public void ShortNamesStayWhole()
        {
            Sector[] all = Make("A", "b2", "");
            Assert.Equal("A", all[0].Tag(all));
            Assert.Equal("B2", all[1].Tag(all));
            Assert.Equal("?", all[2].Tag(all));
        }
    }
}
