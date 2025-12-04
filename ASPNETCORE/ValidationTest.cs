using System.ComponentModel.DataAnnotations;

namespace API
{
    public class ValidationTest : IValidatableObject
    {
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            throw new NotImplementedException();
        }
    }
}
