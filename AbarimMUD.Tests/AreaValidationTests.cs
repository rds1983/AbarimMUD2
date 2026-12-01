using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class AreaValidationTests
{
    private static Area CreateValidArea() => new()
    {
        Name = "Test Area",
        Description = "An area used by tests.",
        RoomIdRange = new RoomIdRange(1, 10),
        RepopPeriodMinutes = 5,
        Rooms =
        {
            new Room
            {
                Id = 1,
                Name = "Hall",
                Description = "A plain stone hall.",
                Exits = { [Direction.East] = 2 },
            },
            new Room
            {
                Id = 2,
                Name = "Chamber",
                Description = "A small dusty chamber.",
                Exits = { [Direction.West] = 1 },
            },
        },
    };

    [Fact]
    public void Validate_AcceptsValidArea()
    {
        CreateValidArea().Validate();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RejectsEmptyName(string name)
    {
        var area = CreateValidArea();
        area.Name = name;

        Assert.Throws<GameDataException>(area.Validate);
    }

    [Fact]
    public void Validate_RejectsEmptyDescription()
    {
        var area = CreateValidArea();
        area.Description = "";

        Assert.Throws<GameDataException>(area.Validate);
    }

    [Fact]
    public void Validate_RejectsReversedRoomIdRange()
    {
        var area = CreateValidArea();
        area.RoomIdRange = new RoomIdRange(10, 5);

        Assert.Throws<GameDataException>(area.Validate);
    }

    [Fact]
    public void Validate_RejectsNonPositiveRepopPeriod()
    {
        var area = CreateValidArea();
        area.RepopPeriodMinutes = 0;

        Assert.Throws<GameDataException>(area.Validate);
    }

    [Fact]
    public void Validate_RejectsRoomOutsideIdRange()
    {
        var area = CreateValidArea();
        area.Rooms[0].Id = 42;

        Assert.Throws<GameDataException>(area.Validate);
    }

    [Fact]
    public void Validate_RejectsDuplicateRoomId()
    {
        var area = CreateValidArea();
        area.Rooms[1].Id = 1;

        Assert.Throws<GameDataException>(area.Validate);
    }

    [Fact]
    public void Validate_RejectsRoomWithoutName()
    {
        var area = CreateValidArea();
        area.Rooms[0].Name = "";

        Assert.Throws<GameDataException>(area.Validate);
    }

    [Fact]
    public void Validate_RejectsRoomWithoutDescription()
    {
        var area = CreateValidArea();
        area.Rooms[0].Description = "";

        Assert.Throws<GameDataException>(area.Validate);
    }
}
