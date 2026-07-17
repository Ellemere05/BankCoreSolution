using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class ValidationLibraryTests
    {
        private ValidationService _validationService;

        [TestInitialize]
        public void TestInitialize()
        {
            _validationService = new ValidationService();
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _validationService = null;
        }

        [TestMethod]
        public void TC_VALD_001_isvalidemail_wellformedemail_returntrue()
        {
            string validEmail = "amy.baker@example.com";
            bool result = _validationService.IsValidEmail(validEmail);
            Assert.IsTrue(result);
            StringAssert.Contains(validEmail, "@");
        }

        [TestMethod]
        public void TC_VALD_002_isvalidpassword_strongpassword_returntrue()
        {
            string strongPassword = "Strong!Password123";
            bool result = _validationService.IsValidPassword(strongPassword);
            Assert.IsTrue(result);
        }

        [DataTestMethod]
        [DataRow("9001015009087")]
        [DataRow("8804106123082")]
        public void TC_VALD_003_isvalidsouthafricanidnumber_correctlystructured_returntrue(string validId)
        {
            bool result = _validationService.IsValidSouthAfricanIdNumber(validId);
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void TC_VALD_005_isvalidname_cleanalphaname_returntrue()
        {
            string validName = "Amy-Lee Baker";
            bool result = _validationService.IsValidName(validName);
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void TC_VALD_006_isvalidbranchcode_standardpattern_returntrue()
        {
            string validBranchCode = "123456";
            bool result = _validationService.IsValidBranchCode(validBranchCode);
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void TC_VALD_007_isvalidemail_malformedemail_returnfailure()
        {
            string malformedEmail = "amybakerexample.com";
            bool result = _validationService.IsValidEmail(malformedEmail);
            Assert.IsFalse(result);
        }

        [DataTestMethod]
        [DataRow("NOLOWERCASE1!")]
        [DataRow("nouppercase1!")]
        [DataRow("NoNumbersHere!")]
        [DataRow("NoSpecialChars12")]
        public void TC_VALD_008to011_isvalidpassword_missingmandatoryelements_returnfailure(string weakPassword)
        {
            bool result = _validationService.IsValidPassword(weakPassword);
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void TC_VALD_012_isvalidsouthafricanidnumber_invalidchecksum_returnfailure()
        {
            string invalidChecksumId = "9001015009088";
            bool result = _validationService.IsValidSouthAfricanIdNumber(invalidChecksumId);
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void TC_VALD_013_isvalidsouthafricanidnumber_containsletters_returnfailure()
        {
            string contaminatedId = "9001A15009087";
            bool result = _validationService.IsValidSouthAfricanIdNumber(contaminatedId);
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void TC_VALD_015_issafeinput_containshtmltags_returnfailure()
        {
            string maliciousInput = "<script>alert('xss');</script>";
            bool result = _validationService.IsSafeInput(maliciousInput);
            Assert.IsFalse(result);
        }

        [DataTestMethod]
        [DataRow("SELECT * FROM Users")]
        [DataRow("DROP TABLE Accounts")]
        [DataRow("value'; UPDATE Users SET IsAdmin=1; --")]
        public void TC_VALD_016_issafeinput_containssqlkeywords_returnfailure(string maliciousInput)
        {
            bool result = _validationService.IsSafeInput(maliciousInput);
            Assert.IsFalse(result);
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        public void TC_VALD_017_018_nullorwhitespaceinput_returnfailure(string emptyInput)
        {
            Assert.IsFalse(_validationService.IsValidEmail(emptyInput));
            Assert.IsFalse(_validationService.IsValidPassword(emptyInput));
            Assert.IsFalse(_validationService.IsValidName(emptyInput));
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber(emptyInput));
            Assert.IsFalse(_validationService.IsValidBranchCode(emptyInput));
        }

        [TestMethod]
        public void TC_VALD_019_isvalidpassword_exactly8characters_boundarytest()
        {
            string boundaryPassword = "1!aA5678";
            bool result = _validationService.IsValidPassword(boundaryPassword);
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void TC_VALD_020_isvalidpassword_exactly7characters_boundarytest()
        {
            string shortPassword = "1!aA567";
            bool result = _validationService.IsValidPassword(shortPassword);
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void TC_VALD_023_isvalidsouthafricanidnumber_exactly13characters_boundarytest()
        {
            string exactly13Id = "9001015009087";
            bool result = _validationService.IsValidSouthAfricanIdNumber(exactly13Id);
            Assert.IsTrue(result);
        }

        [DataTestMethod]
        [DataRow("900101500908")]
        [DataRow("90010150090871")]
        public void TC_VALD_024_025_isvalidsouthafricanidnumber_outside13characterboundary_boundarytest(string invalidId)
        {
            bool result = _validationService.IsValidSouthAfricanIdNumber(invalidId);
            Assert.IsFalse(result);
        }

        [DataTestMethod]
        [DataRow("ThisIsAValidAccountNameThatIsExactly50CharactersLong")]
        [DataRow("ThisIsAnInvalidAccountNameThatIsExactly51CharactersLong1")]
        public void TC_VALD_021_022_isvalidname_boundarycheck_boundarytest(string name)
        {
            bool expected = name.Length <= 50;
            Assert.AreEqual(expected, _validationService.IsValidName(name));
        }

        [TestMethod]
        public void TC_VALD_026_issafeinput_largepayload_returntrue()
        {
            string largeInput = new string('A', 2097150);
            Assert.IsTrue(_validationService.IsSafeInput(largeInput));
        }

        [TestMethod]
        public void isvalidsouthafricanidnumber_validid_returntrue()
        {
            Assert.IsTrue(_validationService.IsValidSouthAfricanIdNumber("9001015009087"));
        }

        [TestMethod]
        public void isvalidsouthafricanidnumber_invalidlength_returnfailure()
        {
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("900101500908"));
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("90010150090871"));
        }

        [TestMethod]
        public void isvalidsouthafricanidnumber_containsletters_returnfailure()
        {
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("900101500908A"));
        }

        [TestMethod]
        public void isvalidsouthafricanidnumber_invalidday_returnfailure()
        {
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("9001325009087"));
        }

        [TestMethod]
        public void isvalidsouthafricanidnumber_invalidchecksum_returnfailure()
        {
            Assert.IsFalse(_validationService.IsValidSouthAfricanIdNumber("9001015009081"));
        }

        [TestMethod]
        public void isvalidsouthafricanidnumber_month13_boundarytest()
        {
            bool result = _validationService.IsValidSouthAfricanIdNumber("9013015009087");
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void isvalidsouthafricanidnumber_month1to12_returntrue()
        {
            Assert.IsTrue(_validationService.IsValidSouthAfricanIdNumber("9001015009087"));
            Assert.IsTrue(_validationService.IsValidSouthAfricanIdNumber("9012015009087"));
        }

        [DataTestMethod]
        [DataRow("BC1234567890", true)]
        [DataRow("bc1234567890", false)]
        [DataRow("BC12345", false)]
        [DataRow("AB1234567890", false)]
        [DataRow("", false)]
        public void isvalidaccountnumber_validatescorrectly_returntrue()
        {
            string accNum = "BC1234567890";
            bool expected = true;
            Assert.AreEqual(expected, _validationService.IsValidAccountNumber(accNum));
        }

        [DataTestMethod]
        [DataRow(50.00, true)]
        [DataRow(0.00, false)]
        [DataRow(1000000.00, false)]
        public void isvalidamount_validatescorrectly_returntrue(double amount, bool expected)
        {
            Assert.AreEqual(expected, _validationService.IsValidAmount((decimal)amount));
        }

        [TestMethod]
        public void isvalidamount_exactmaxboundary_boundarytest()
        {
            bool result = _validationService.IsValidAmount(999999.99m);
            Assert.IsFalse(result);
        }

        [DataTestMethod]
        [DataRow("Valid_User.1", true)]
        [DataRow("a", false)]
        [DataRow("ThisUsernameIsWayTooLong123", false)]
        [DataRow("Invalid@User", false)]
        [DataRow("", false)]
        public void isvalidusername_validatescorrectly_returntrue(string username, bool expected)
        {
            Assert.AreEqual(expected, _validationService.IsValidUsername(username));
        }

        [TestMethod]
        public void isvalidname_toolong_returnfailure()
        {
            string longName = new string('A', 101);
            Assert.IsFalse(_validationService.IsValidName(longName));
        }

        [TestMethod]
        public void isvalidname_tooshort_returnfailure()
        {
            Assert.IsFalse(_validationService.IsValidName("A"));
        }
    }
}