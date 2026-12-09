using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public enum SpaceType
{
    Individual,
    Group
}


public static class SpaceTypeParser
{
    public static Result<SpaceType, InvalidSpaceType> Parse(string? raw) =>
        raw switch
        {
            "Individual" => SpaceType.Individual,
            "Group" => SpaceType.Group,
            _ => new InvalidSpaceType(raw),
        };
}
