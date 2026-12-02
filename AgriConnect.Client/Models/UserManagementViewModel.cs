
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Client.Models
{
    public class UserManagementViewModel : IValidatableObject
    {
        [Required]
        public string UserRole { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        // Farmer and Officer
        public string? FullName { get; set; }

        // Supplier
        public string? CompanyName { get; set; }
        public string? ContactPerson { get; set; }

        // Common details
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? District { get; set; }

        // Officer
        public string? Designation { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (UserRole == "Farmer")
            {
                if (string.IsNullOrWhiteSpace(FullName))
                {
                    yield return new ValidationResult(
                        "Farmer full name is required.",
                        new[] { nameof(FullName) });
                }
            }
            else if (UserRole == "Supplier")
            {
                if (string.IsNullOrWhiteSpace(CompanyName))
                {
                    yield return new ValidationResult(
                        "Company name is required.",
                        new[] { nameof(CompanyName) });
                }

                if (string.IsNullOrWhiteSpace(ContactPerson))
                {
                    yield return new ValidationResult(
                        "Contact person is required.",
                        new[] { nameof(ContactPerson) });
                }
            }
            else if (UserRole == "Officer")
            {
                if (string.IsNullOrWhiteSpace(FullName))
                {
                    yield return new ValidationResult(
                        "Officer full name is required.",
                        new[] { nameof(FullName) });
                }

                if (string.IsNullOrWhiteSpace(Designation))
                {
                    yield return new ValidationResult(
                        "Officer designation is required.",
                        new[] { nameof(Designation) });
                }
            }
            else
            {
                yield return new ValidationResult(
                    "Please select Farmer, Supplier or Officer.",
                    new[] { nameof(UserRole) });
            }
        }
    }
}
