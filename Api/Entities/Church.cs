using System.ComponentModel.DataAnnotations;

namespace Stewardship;

public class Church
{
    public int Id { get; set; }

    [MaxLength(100)]
    public required string Name { get; set; }
}