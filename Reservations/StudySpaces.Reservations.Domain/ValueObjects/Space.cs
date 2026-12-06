using StudySpaces.Functional;

namespace StudySpaces.Reservations.Domain.ValueObjects;



public sealed record Space
{
    public SpaceId Id { get; }
    public SpaceType Type { get; }
    public int Capacity { get; }
    public IReadOnlySet<Equipment> Equipment { get; }


    /**
     *  Space
     */
    private Space(SpaceId id, SpaceType type, int capacity, IReadOnlySet<Equipment> equipment)
    {
        Id = id;
        Type = type;
        Capacity = capacity;
        Equipment = equipment;
    }


    public static Result<Space, SpaceError> Create(SpaceId id, SpaceType type, int capacity, IEnumerable<Equipment> equipment)
    {
        if (capacity < 1)
        {
            return new SpaceError.CapacityTooSmall(id, capacity);
        }

        if (type == SpaceType.Individual && capacity != 1)
        {
            return new SpaceError.IndividualCapacityNotOne(id, capacity);
        }

        return new Space(id, type, capacity, equipment.ToHashSet());
    }


    public bool CanHost(Participants participants) => participants.Value <= Capacity;

    public IReadOnlyList<Equipment> MissingEquipment(IEnumerable<Equipment> required) =>
        [.. required.Where(item => !Equipment.Contains(item)).Distinct().Order()];
}
