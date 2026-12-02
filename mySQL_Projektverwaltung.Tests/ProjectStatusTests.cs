using System;
using mySQL_Projektverwaltung;
using Xunit;

namespace mySQL_Projektverwaltung.Tests
{
    public class ProjectStatusTests
    {
        [Theory]
        [InlineData(0, ProjectStatus.Open)]
        [InlineData(1, ProjectStatus.Completed)]
        [InlineData(2, ProjectStatus.Paused)]
        [InlineData(5, ProjectStatus.Completed)]   // wie früher: alles ungleich 0 ist "abgeschlossen", nur 2 ist neu
        public void FromDb_Numbers(int value, ProjectStatus expected)
        {
            Assert.Equal(expected, ProjectStatusInfo.FromDb(value));
        }

        [Fact]
        public void FromDb_HandlesNullBoolAndText()
        {
            Assert.Equal(ProjectStatus.Open, ProjectStatusInfo.FromDb(null));
            Assert.Equal(ProjectStatus.Open, ProjectStatusInfo.FromDb(DBNull.Value));
            Assert.Equal(ProjectStatus.Completed, ProjectStatusInfo.FromDb(true));
            Assert.Equal(ProjectStatus.Open, ProjectStatusInfo.FromDb(false));
            Assert.Equal(ProjectStatus.Paused, ProjectStatusInfo.FromDb("2"));
            Assert.Equal(ProjectStatus.Completed, ProjectStatusInfo.FromDb("True"));
            Assert.Equal(ProjectStatus.Open, ProjectStatusInfo.FromDb("abc"));
        }

        [Fact]
        public void Next_CyclesThroughAllStates()
        {
            Assert.Equal(ProjectStatus.Completed, ProjectStatusInfo.Next(ProjectStatus.Open));
            Assert.Equal(ProjectStatus.Paused, ProjectStatusInfo.Next(ProjectStatus.Completed));
            Assert.Equal(ProjectStatus.Open, ProjectStatusInfo.Next(ProjectStatus.Paused));
        }

        [Fact]
        public void ToDb_UsesStoredNumbers()
        {
            Assert.Equal(0, ProjectStatusInfo.ToDb(ProjectStatus.Open));
            Assert.Equal(1, ProjectStatusInfo.ToDb(ProjectStatus.Completed));
            Assert.Equal(2, ProjectStatusInfo.ToDb(ProjectStatus.Paused));
        }
    }
}
