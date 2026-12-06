namespace StudySpaces.Reservations.Data.Entities;



public sealed class SpaceEntity
{
    public required string SpaceId { get; set; }
    public required string Name { get; set; }
    public required string Type { get; set; }
    public int Capacity { get; set; }
    public List<SpaceEquipmentEntity> Equipment { get; set; } = [];
}
