using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace delibackend.model.DB;

[Table("user_table")]
public class UserTable
{
    [Key]
    public int UserId {get;set;}
    public string UserName {get;set;} =null!;
    public string PhoneNumber {get;set;}= null!;
    public string Email {get;set;} = null!;
    public DriverTable? Driver {get;set;}
}