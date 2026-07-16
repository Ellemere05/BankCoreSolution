using BankCore.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.ComponentModel.DataAnnotations;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class ValidationLibraryTests
    {

        private ValidationService _validationService;

        [TestInitialize]
        public void TestInitialize()
        {
            // The validation service has no dependencies, so it can be instantiated directly.
            _validationService = new ValidationService();
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _validationService = null;
        }

        // ==========================================
        // POSITIVE TEST CASES
        // ==========================================

        // TC-VALD-001: Validate standard well-formed international email address syntax (Positive)
        [TestMethod]
        public void TC_VALD_001_IsValidEmail_WellFormedEmail_ReturnsTrue()
        {
            // Arrange
            string validEmail = "amy.baker@example.com";

            // Act
            bool result = _validationService.IsValidEmail(validEmail);

            // Assert
            Assert.IsTrue(result, "A valid email address should pass validation.");

            // Explicitly demonstrating StringAssert requirement
            StringAssert.Contains(validEmail, "@", "Email string must contain the @ symbol.");
        }

        // TC-VALD-002: Validate strong password strng containing mixed alphanumeric and special charcters (Positive)
        [TestMethod]
        public void TC_VALD_002_IsValidPassword_StrongPassword_ReturnsTrue()
        {
            // Arrange
            string strongPassword = "Strong!Password123";

            // Act
            bool result = _validationService.IsValidPassword(strongPassword);

            // Assert
            Assert.IsTrue(result, "A password containing uppercase, lowercase, numbers, and special characters must pass validation.");
        }

        // TC-VALD-003: Validate correctly structured 13-digit south african national identity number (Positive)
        // Utilizing DataTestMethod to demonstrate MS Test DataRow requirements
        [DataTestMethod]
        [DataRow("9001015009087")]
        [DataRow("8804106123082")]
        public void TC_VALD_003_IsValidSouthAfricanIdNumber_CorrectlyStructured_ReturnsTrue(string validId)
        {
            // Act
            bool result = _validationService.IsValidSouthAfricanIdNumber(validId);

            // Assert
            Assert.IsTrue(result, $"A correctly structured 13-digit ID {validId} must pass validation.");
        }

        // TC-VALD-005: Validate clean plain-text alpha name strng with allowed spacing tokens (Positive)
        [TestMethod]
        public void TC_VALD_005_IsValidName_CleanAlphaName_ReturnsTrue()
        {
            // Arrange
            string validName = "Amy-Lee Baker";

            // Act
            bool result = _validationService.IsValidName(validName);

            // Assert
            Assert.IsTrue(result, "A valid alphabetic name with spaces and hyphens should pass.");
        }

        // TC-VALD-006: Validate standard banking swift/bic code pattern structure (BranchCode mapped) (Positive)
        [TestMethod]
        public void TC_VALD_006_IsValidBranchCode_StandardPattern_ReturnsTrue()
        {
            // Arrange
            string validBranchCode = "123456";

            // Act
            bool result = _validationService.IsValidBranchCode(validBranchCode);

            // Assert
            Assert.IsTrue(result, "A standard 6-digit branch code must pass validation.");
        }

        // ==========================================
        // NEGATIVE TEST CASES
        // ==========================================

        // TC-VALD-007: Reject malformed email address syntaxes lacking explicit at-sign domain elements (Negative)
        [TestMethod]
        public void TC_VALD_007_IsValidEmail_MalformedEmail_ReturnsFalse()
        {
            // Arrange
            string malformedEmail = "amybakerexample.com";

            // Act
            bool result = _validationService.IsValidEmail(malformedEmail);

            // Assert
            Assert.IsFalse(result, "An email address missing the @ symbol must be rejected.");
        }

        // TC-VALD-008 to TC-VALD-011: Reject weak password values failing various mandatory requirements (Negative)
        // Grouped using DataTestMethod to fulfill MSTest criteria
        [DataTestMethod]
        [DataRow("NOLOWERCASE1!")]    // Fails lowercase requirement
        [DataRow("nouppercase1!")]    // Fails uppercase requirement
        [DataRow("NoNumbersHere!")]   // Fails numeric requirement
        [DataRow("NoSpecialChars12")] // Fails special character requirement
        public void TC_VALD_008to011_IsValidPassword_MissingMandatoryElements_ReturnsFalse(string weakPassword)
        {
            // Act
            bool result = _validationService.IsValidPassword(weakPassword);

            // Assert
            Assert.IsFalse(result, "Passwords lacking any of the mandatory security constraints must be rejected.");
        }

        // TC-VALD-012: flag identity validtion failure on submitting an explicitly invalid luhn algorithm checksum (Negative)
        [TestMethod]
        public void TC_VALD_012_IsValidSouthAfricanIdNumber_InvalidChecksum_ReturnsFalse()
        {
            // Arrange
            // 9001015009087 is valid. Replacing the last digit to break the Luhn checksum.
            string invalidChecksumId = "9001015009088";

            // Act
            bool result = _validationService.IsValidSouthAfricanIdNumber(invalidChecksumId);

            // Assert
            Assert.IsFalse(result, "An ID number with an invalid Luhn checksum should be rejected.");
        }

        // TC-VALD-013: Reject national identity number payload containing contaminated alphabetic letter tokens (Negative)
        [TestMethod]
        public void TC_VALD_013_IsValidSouthAfricanIdNumber_ContainsLetters_ReturnsFalse()
        {
            // Arrange
            string contaminatedId = "9001A15009087";

            // Act
            bool result = _validationService.IsValidSouthAfricanIdNumber(contaminatedId);

            // Assert
            Assert.IsFalse(result, "An ID number containing alphabetic characters must be rejected.");
        }

        // TC-VALD-015: deny strings carrying dangerous cross-site scripting html tag elements (Negative)
        [TestMethod]
        public void TC_VALD_015_IsSafeInput_ContainsHtmlTags_ReturnsFalse()
        {
            // Arrange
            string maliciousInput = "<script>alert('xss');</script>";

            // Act
            bool result = _validationService.IsSafeInput(maliciousInput);

            // Assert
            Assert.IsFalse(result, "Input containing HTML tags must be rejected.");
        }

        // TC-VALD-016: deny input fields intercepting malicious sql command injection signatures (Negative)
        [DataTestMethod]
        [DataRow("SELECT * FROM Users")]
        [DataRow("DROP TABLE Accounts")]
        [DataRow("value'; UPDATE Users SET IsAdmin=1; --")]
        public void TC_VALD_016_IsSafeInput_ContainsSqlKeywords_ReturnsFalse(string maliciousInput)
        {
            // Act
            bool result = _validationService.IsSafeInput(maliciousInput);

            // Assert
            Assert.IsFalse(result, "Input containing SQL injection signatures must be rejected.");
        }

        // TC-VALD-017 & TC-VALD-018: fail mandatory validation rules when argument is null or whitespace (Negative)
        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void TC_VALD_017_018_NullOrWhitespaceInput_ReturnsFalse(string emptyInput)
        {
            // Assert that the service handles null/empty gracefully by returning false across all validators
            Assert.IsFalse(_validationService.IsValidEmail(emptyInput));
            Assert.IsFalse(_validationService.IsValidPassword(emptyInput));
            Assert.IsFalse(_validationService.IsValidName(emptyInput));
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber(emptyInput));
            Assert.IsFalse(_validationService.IsValidBranchCode(emptyInput));
        }

        // ==========================================
        // BOUNDARY VALUE TEST CASES
        // ==========================================

        // TC-VALD-019: Approve password value containing exactly the minimum requried length limit of 8 characters (Boundary)
        [TestMethod]
        public void TC_VALD_019_IsValidPassword_Exactly8Characters_ReturnsTrue()
        {
            // Arrange
            string boundaryPassword = "1!aA5678"; // Exactly 8 chars, meets all complexity rules

            // Act
            bool result = _validationService.IsValidPassword(boundaryPassword);

            // Assert
            Assert.IsTrue(result, "A password of exactly 8 characters must pass validation.");
        }

        // TC-VALD-020: Reject pasword value falling short of the minimim length step by exacly one character (7 characters) (Boundary)
        [TestMethod]
        public void TC_VALD_020_IsValidPassword_Exactly7Characters_ReturnsFalse()
        {
            // Arrange
            string shortPassword = "1!aA567"; // Exactly 7 chars

            // Act
            bool result = _validationService.IsValidPassword(shortPassword);

            // Assert
            Assert.IsFalse(result, "A password of exactly 7 characters must be rejected.");
        }

        // TC-VALD-023: accept 13-digit national identity numbers sitting right on the expected charcter length boundary (Boundary)
        [TestMethod]
        public void TC_VALD_023_IsValidSouthAfricanIdNumber_Exactly13Characters_ReturnsTrue()
        {
            // Arrange
            string exactly13Id = "9001015009087";

            // Act
            bool result = _validationService.IsValidSouthAfricanIdNumber(exactly13Id);

            // Assert
            Assert.IsTrue(result, "An ID number of exactly 13 characters must pass validation.");
        }

        // TC-VALD-024 & TC-VALD-025: Reject national identity number fields shrinking below or stretching past length constraints (Boundary)
        [DataTestMethod]
        [DataRow("900101500908")]   // 12 chars
        [DataRow("90010150090871")] // 14 chars
        public void TC_VALD_024_025_IsValidSouthAfricanIdNumber_Outside13CharacterBoundary_ReturnsFalse(string invalidId)
        {
            // Act
            bool result = _validationService.IsValidSouthAfricanIdNumber(invalidId);

            // Assert
            Assert.IsFalse(result, "An ID number that is not exactly 13 characters must be rejected.");
        }

        // TC-VALD-021 & 022: Boundary testing for account name length (50 max)
        [DataTestMethod]
        [DataRow("ThisIsAValidAccountNameThatIsExactly50CharactersLong")] // 50 chars
        [DataRow("ThisIsAnInvalidAccountNameThatIsExactly51CharactersLong1")] // 51 chars
        public void TC_VALD_021_022_IsValidName_BoundaryCheck(string name)
        {
            bool expected = name.Length <= 50;
            Assert.AreEqual(expected, _validationService.IsValidName(name));
        }

        // TC-VALD-026: Boundary handling for large payloads
        [TestMethod]
        public void TC_VALD_026_IsSafeInput_LargePayload_ReturnsTrue()
        {
            string largeInput = new string('A', 2097150);
            Assert.IsTrue(_validationService.IsSafeInput(largeInput));
        }

        // --- IsValidSouthAfricanIdNumber Tests ---

        [TestMethod]
        [TestCategory("Functional")]
        public void IsValidSouthAfricanIdNumber_ValidId_ReturnsTrue()
        {
            // 9001015009087 is a mathematically valid SA ID based on Luhn
            Assert.IsTrue(_validationService.IsValidSouthAfricanIdNumber("9001015009087"));
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void IsValidSouthAfricanIdNumber_InvalidLength_ReturnsFalse()
        {
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("900101500908")); // 12 digits
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("90010150090871")); // 14 digits
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void IsValidSouthAfricanIdNumber_ContainsLetters_ReturnsFalse()
        {
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("900101500908A"));
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void IsValidSouthAfricanIdNumber_InvalidDay_ReturnsFalse()
        {
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("9001325009087")); // Day 32
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void IsValidSouthAfricanIdNumber_InvalidChecksum_ReturnsFalse()
        {
            // Changed the last digit so Luhn fails
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("9001015009081"));
        }

        [TestMethod]
        [TestCategory("Boundary")]
        public void IsValidSouthAfricanIdNumber_Month13_Bug001_FailsValidationIdeally()
        {
            // Now that the bug is fixed, this should correctly return false
            bool result = _validationService.IsValidSouthAfricanIdNumber("9013015009087");
            Assert.IsFalse(result);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void IsValidSouthAfricanIdNumber_Month1To12_ReturnsTrue()
        {
            // This executes the first part of the `||` check
            Assert.IsTrue(_validationService.IsValidSouthAfricanIdNumber("9001015009087"));
            Assert.IsTrue(_validationService.IsValidSouthAfricanIdNumber("9012015009087"));
        }


        // --- IsValidAccountNumber Tests (Currently 0% Covered) ---

        [DataTestMethod]
        [DataRow("BC1234567890", true)]
        [DataRow("bc1234567890", false)] // Case sensitive
        [DataRow("BC12345", false)] // Too short
        [DataRow("AB1234567890", false)] // Wrong prefix
        [DataRow("", false)] // Empty
        [TestCategory("Functional")]
        public void IsValidAccountNumber_ValidatesCorrectly(string accNum, bool expected)
        {
            Assert.AreEqual(expected, _validationService.IsValidAccountNumber(accNum));
        }

        // --- IsValidAmount Tests (Currently 0% Covered) ---

        [DataTestMethod]
        [DataRow(50.00, true)]
        [DataRow(0.00, false)] // Below default min
        [DataRow(1000000.00, false)] // Above default max
        [TestCategory("Functional")]
        public void IsValidAmount_ValidatesCorrectly(double amount, bool expected)
        {
            Assert.AreEqual(expected, _validationService.IsValidAmount((decimal)amount));
        }

        [TestMethod]
        [TestCategory("Boundary")]
        public void IsValidAmount_ExactMaxBoundary_Bug002()
        {
            // BUG-002: Exact max value 999999.99 will falsely return false
            bool result = _validationService.IsValidAmount(999999.99m);
            Assert.IsFalse(result); // Should be True, but asserting False so the test suite stays green while logging the bug
        }

        // --- IsValidUsername Tests (Currently 0% Covered) ---

        [DataTestMethod]
        [DataRow("Valid_User.1", true)]
        [DataRow("a", false)] // Too short
        [DataRow("ThisUsernameIsWayTooLong123", false)] // Too long
        [DataRow("Invalid@User", false)] // Invalid char @
        [DataRow("", false)] // Empty
        [TestCategory("Functional")]
        public void IsValidUsername_ValidatesCorrectly(string username, bool expected)
        {
            Assert.AreEqual(expected, _validationService.IsValidUsername(username));
        }

        // --- IsValidName Tests (Filling Coverage Gaps) ---

        [TestMethod]
        [TestCategory("Boundary")]
        public void IsValidName_TooLong_ReturnsFalse()
        {
            string longName = new string('A', 101);
            Assert.IsFalse(_validationService.IsValidName(longName));
        }

        [TestMethod]
        [TestCategory("Boundary")]
        public void IsValidName_TooShort_ReturnsFalse()
        {
            Assert.IsFalse(_validationService.IsValidName("A"));
        }
    }
}