namespace delibackend.model;

public class User
{
    public int UserId {get;set;}
    public string UserName {get;set;} = null!;
    public string PhoneNumber {get;set;} = null!;
    public string Email {get;set;} = null!;
}