using System.ComponentModel.DataAnnotations;

public class AccountEditViewModel
{
    public string Username { get; set; } = null!;
    public int? AccountTypeId { get; set; }
    public bool IsActive { get; set; }

    [DataType(DataType.Password)]
    public string? NewPassword { get; set; } // Không map database
}
