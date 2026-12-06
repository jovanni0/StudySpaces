using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.ValueObjects;



public sealed class SpaceTests
{
    private static readonly SpaceId GroupRoom = Ok(SpaceId.Create("S-102"));
    private static readonly SpaceId SingleRoom = Ok(SpaceId.Create("S-001"));

    [Fact]
    public void Create_accepts_a_group_room_with_equipment()
    {
        Space space = Ok(Space.Create(GroupRoom, SpaceType.Group, 8, [Equipment.Projector, Equipment.Whiteboard]));

        Assert.Equal(8, space.Capacity);
        Assert.Contains(Equipment.Projector, space.Equipment);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_rejects_a_capacity_below_one(int capacity)
    {
        Assert.IsType<SpaceError.CapacityTooSmall>(Error(Space.Create(GroupRoom, SpaceType.Group, capacity, [])));
    }

    [Fact]
    public void Create_rejects_an_individual_room_for_more_than_one_person()
    {
        Assert.IsType<SpaceError.IndividualCapacityNotOne>(Error(Space.Create(SingleRoom, SpaceType.Individual, 2, [])));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void CanHost_compares_participants_with_capacity(int participants, bool expected)
    {
        Space space = Ok(Space.Create(GroupRoom, SpaceType.Group, 8, []));

        Assert.Equal(expected, space.CanHost(Ok(Participants.Create(participants))));
    }

    [Fact]
    public void MissingEquipment_lists_only_what_the_room_lacks()
    {
        Space space = Ok(Space.Create(GroupRoom, SpaceType.Group, 8, [Equipment.Projector]));

        Assert.Equal([Equipment.Whiteboard, Equipment.Computer],
            space.MissingEquipment([Equipment.Computer, Equipment.Projector, Equipment.Whiteboard]));
        Assert.Empty(space.MissingEquipment([Equipment.Projector]));
    }
}
