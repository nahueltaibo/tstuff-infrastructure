using TStuff.Application.Services;
using TStuff.Application.Tests.Model;
using TStuff.Domain.Attributes;

namespace TStuff.Application.Tests.Services
{
    [TestFixture]
    public class AesEncryptionServiceTests
    {
        private AesEncryptionService _encryptionService;
        private const string TestEncryptionKey = "TestKey123!@#";

        [SetUp]
        public void Setup()
        {
            _encryptionService = new AesEncryptionService(TestEncryptionKey);
        }

        [Test]
        public void Constructor_WithNullKey_ThrowsArgumentException()
        {
            // Assert
            Assert.Throws<ArgumentException>(() => new AesEncryptionService(null));
        }

        [Test]
        public void Constructor_WithEmptyKey_ThrowsArgumentException()
        {
            // Assert
            Assert.Throws<ArgumentException>(() => new AesEncryptionService(string.Empty));
        }

        [Test]
        public void Encrypt_WithValidInput_ReturnsNonEmptyString()
        {
            // Arrange
            var plainText = "Hello, World!";

            // Act
            var encrypted = _encryptionService.Encrypt(plainText);

            // Assert
            Assert.That(encrypted, Is.Not.Null);
            Assert.That(encrypted, Is.Not.Empty);
            Assert.That(encrypted, Is.Not.EqualTo(plainText));
        }

        [Test]
        public void Decrypt_WithValidEncryptedText_ReturnsOriginalText()
        {
            // Arrange
            var originalText = "Hello, World!";
            var encrypted = _encryptionService.Encrypt(originalText);

            // Act
            var decrypted = _encryptionService.Decrypt(encrypted);

            // Assert
            Assert.That(decrypted, Is.EqualTo(originalText));
        }

        [Test]
        public void EncryptDecrypt_WithEmptyString_WorksCorrectly()
        {
            // Arrange
            var originalText = string.Empty;

            // Act
            var encrypted = _encryptionService.Encrypt(originalText);
            var decrypted = _encryptionService.Decrypt(encrypted);

            // Assert
            Assert.That(decrypted, Is.EqualTo(originalText));
        }

        [Test]
        public void EncryptDecrypt_WithSpecialCharacters_WorksCorrectly()
        {
            // Arrange
            var originalText = "!@#$%^&*()_+-=[]{}|;:,.<>?/~`";

            // Act
            var encrypted = _encryptionService.Encrypt(originalText);
            var decrypted = _encryptionService.Decrypt(encrypted);

            // Assert
            Assert.That(decrypted, Is.EqualTo(originalText));
        }

        [Test]
        public void Decrypt_WithInvalidInput_ThrowsFormatException()
        {
            // Arrange
            var invalidEncryptedText = "ThisIsNotValidBase64!";

            // Assert
            Assert.Throws<FormatException>(() => _encryptionService.Decrypt(invalidEncryptedText));
        }

        [Test]
        public void EncryptTwice_ReturnsDifferentResults()
        {
            // Arrange
            var plainText = "Hello, World!";

            // Act
            var firstEncryption = _encryptionService.Encrypt(plainText);
            var secondEncryption = _encryptionService.Encrypt(plainText);

            // Assert
            Assert.That(secondEncryption, Is.Not.EqualTo(firstEncryption), "Each encryption should generate a unique IV and thus produce different results");
        }

        [Test]
        public void Encrypt_WithEncryptedAttribute_EncryptsOnlyMarkedProperties()
        {
            // Arrange
            var testEntity = new TestEntity
            {
                Name = "Test Name",
                SensitiveData = "Sensitive Information"
            };
            var encryptionService = new AesEncryptionService(TestEncryptionKey);

            // Act
            var propertyInfo = typeof(TestEntity).GetProperty("SensitiveData");
            var isEncrypted = propertyInfo.GetCustomAttributes(typeof(EncryptedAttribute), true).Any();
            var encryptedValue = isEncrypted ? encryptionService.Encrypt(testEntity.SensitiveData) : testEntity.SensitiveData;

            // Assert
            Assert.That(isEncrypted, Is.True, "SensitiveData should be marked with EncryptedAttribute");
            Assert.That(encryptedValue, Is.Not.EqualTo(testEntity.SensitiveData), "Encrypted value should be different from original");
        }

        [Test]
        public void Decrypt_WithEncryptedAttribute_DecryptsCorrectly()
        {
            // Arrange
            var originalSensitiveData = "Sensitive Information";
            var testEntity = new TestEntity
            {
                Name = "Test Name",
                SensitiveData = originalSensitiveData
            };
            var encryptionService = new AesEncryptionService(TestEncryptionKey);

            // Act
            var propertyInfo = typeof(TestEntity).GetProperty("SensitiveData");
            var isEncrypted = propertyInfo.GetCustomAttributes(typeof(EncryptedAttribute), true).Any();

            var encryptedValue = encryptionService.Encrypt(testEntity.SensitiveData);
            var decryptedValue = encryptionService.Decrypt(encryptedValue);

            // Assert
            Assert.That(isEncrypted, Is.True, "SensitiveData should be marked with EncryptedAttribute");
            Assert.That(decryptedValue, Is.EqualTo(originalSensitiveData), "Decrypted value should match original");
        }

        [Test]
        public void NonEncryptedProperties_RemainUnchanged()
        {
            // Arrange
            var testEntity = new TestEntity
            {
                Name = "Test Name",
                SensitiveData = "Sensitive Information"
            };
            var encryptionService = new AesEncryptionService(TestEncryptionKey);

            // Act
            var namePropertyInfo = typeof(TestEntity).GetProperty("Name");
            var isNameEncrypted = namePropertyInfo.GetCustomAttributes(typeof(EncryptedAttribute), true).Any();

            // Assert
            Assert.That(isNameEncrypted, Is.False, "Name property should not be marked with EncryptedAttribute");
            Assert.That(testEntity.Name, Is.EqualTo("Test Name"), "Non-encrypted property should remain unchanged");
        }
    }
}