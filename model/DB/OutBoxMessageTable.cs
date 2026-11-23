using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace delibackend.model.DB;

[Table("outbox_message_table")]
public class OutBoxMessageTable
{
    [Key]
    public int Id {get;set;}
    public int OfferId {get;set;}
    public int DriverId {get;set;}
    public string Payload {get;set;} = null!;
    public string EventType {get;set;} = null!;
    public OutBoxStatus Status {get;set;} = OutBoxStatus.Pending;
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset? ProcessedAt {get;set;}
}

public enum OutBoxStatus
{
    Pending,
    Processed,
    Skipped
}