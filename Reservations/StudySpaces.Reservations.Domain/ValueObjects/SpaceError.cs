namespace StudySpaces.Reservations.Domain.ValueObjects;



public abstract record SpaceError
{
    private SpaceError()
    { }


    /**
     *  Capacity is under 1.
     */
    public sealed record CapacityTooSmall(SpaceId Id, int Capacity) : SpaceError;


    /**
     *  An individual space has to have the capacity of 1.
     */
    public sealed record IndividualCapacityNotOne(SpaceId Id, int Capacity) : SpaceError;
}
