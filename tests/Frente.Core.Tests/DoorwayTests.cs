using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-041: las puertas de 3 m son transitables para el buscador de caminos y las fachadas cerradas no.</summary>
    public sealed class DoorwayTests
    {
        private static World WithHouse(params Door[] doors)
        {
            House house = new House(10, 10, 20, 20, doors);
            World world = new World(40, 40, house.Walls(), new Sector[0]);
            world.Houses = new[] { house };
            return world;
        }

        [Theory]
        [InlineData(5.0)]  // x = 15, impar: coincide con un centro de casilla y ya funcionaba
        [InlineData(4.0)]  // x = 14, coordenada par: antes quedaba cerrada en la rejilla
        [InlineData(6.0)]  // x = 16, par
        public void ADoorOnAnyCoordinateLetsThePathfinderIn(double offset)
        {
            World world = WithHouse(new Door(2, offset));
            int outside = world.CellAt(10 + offset, 5);
            int inside = world.CellAt(15, 15);
            Assert.True(world.IsFree(inside));
            Assert.NotEmpty(new Pathfinder(world).Find(outside, inside, 1));
            // La línea por el centro del vano cabe con el cuerpo: el camino es real, no un atajo a través del muro.
            Assert.True(world.WalkableLine(10 + offset, 6, 10 + offset, 14));
        }

        [Fact]
        public void ASealedHouseIsSolidForNavigation()
        {
            World world = WithHouse();
            Assert.False(world.IsFree(world.CellAt(15, 15)));
            Assert.Empty(new Pathfinder(world).Find(world.CellAt(5, 5), world.CellAt(15, 15), 1));
            // Rodearla sigue siendo posible.
            Assert.NotEmpty(new Pathfinder(world).Find(world.CellAt(5, 15), world.CellAt(25, 15), 1));
        }
    }
}
