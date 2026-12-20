using FinCore365.Plugins.Domain;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class LegalEntityIdentifierTests
    {
        [Theory]
        [InlineData("FINCORETESTCLIENT003")]
        [InlineData("  fincoretestclient003 ")]
        public void Accepts_correct_check_digits(string lei) => Assert.True(LegalEntityIdentifier.IsValid(lei));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("FINCORETESTCLIENT00")]    // too short
        [InlineData("FINCORETESTCLIENT004")]   // wrong check digit
        [InlineData("FINCORETSETCLIENT003")]   // two letters swapped
        [InlineData("FINCORETEST-LIENT003")]   // illegal character
        [InlineData("FINCORETESTCLIENT00A")]   // letter in the check digits
        public void Rejects_bad_values(string lei) => Assert.False(LegalEntityIdentifier.IsValid(lei));
    }
}
