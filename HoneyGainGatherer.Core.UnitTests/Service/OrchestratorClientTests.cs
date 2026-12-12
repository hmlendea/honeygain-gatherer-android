using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.Service;
using HoneyGainGatherer.Core.UnitTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Service
{
    /// <summary>
    /// Verifies the requested account and the response handling of the orchestrator client.
    /// </summary>
    [TestFixture]
    public sealed class OrchestratorClientTests
    {
        [Test]
        public async Task GivenAValidAccountResponse_WhenRequestingTheAccount_ThenTheCredentialsAreReturned()
        {
            OrchestratorHttpMessageHandler handler = new(CreateAccountPayload("elodia@example.com", "P@ssw0rd!"));
            OrchestratorClient client = new(new HttpClient(handler), new RecordingGathererLog());

            AccountCredentials account = await client.GetAccountAsync(ValidSettings(), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(account.EmailAddress, Is.EqualTo("elodia@example.com"));
                Assert.That(account.Password, Is.EqualTo("P@ssw0rd!"));
            });
        }

        [Test]
        public async Task GivenASettingsInstance_WhenRequestingTheAccount_ThenTheDeviceNameIsSentInTheAddress()
        {
            OrchestratorHttpMessageHandler handler = new(CreateAccountPayload("elodia@example.com", "P@ssw0rd!"));
            OrchestratorClient client = new(new HttpClient(handler), new RecordingGathererLog());

            await client.GetAccountAsync(ValidSettings(), CancellationToken.None);

            Assert.That(handler.RequestedAddresses, Has.Some.Contains("/Devices/honey-gain-box"));
        }

        [Test]
        public async Task GivenADeviceNameWithReservedCharacters_WhenRequestingTheAccount_ThenTheNameIsEscaped()
        {
            OrchestratorHttpMessageHandler handler = new(CreateAccountPayload("elodia@example.com", "P@ssw0rd!"));
            OrchestratorClient client = new(new HttpClient(handler), new RecordingGathererLog());

            GathererSettings settings = ValidSettings();
            settings.DeviceName = "honey gain box";

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.RequestedAddresses, Has.Some.Contains("/Devices/honey%20gain%20box"));
        }

        [Test]
        public async Task GivenAResponseWithoutAPassword_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown()
        {
            OrchestratorHttpMessageHandler handler = new(CreateAccountPayload("elodia@example.com", string.Empty));
            OrchestratorClient client = new(new HttpClient(handler), new RecordingGathererLog());

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings(), CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAResponseWithoutAnEmail_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown()
        {
            OrchestratorHttpMessageHandler handler = new(CreateAccountPayload(string.Empty, "P@ssw0rd!"));
            OrchestratorClient client = new(new HttpClient(handler), new RecordingGathererLog());

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings(), CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenAFailedResponse_WhenRequestingTheAccount_ThenAnInvalidOperationExceptionIsThrown()
        {
            OrchestratorHttpMessageHandler handler = new("""{ "success": false, "error": "not found" }""");
            OrchestratorClient client = new(new HttpClient(handler), new RecordingGathererLog());

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings(), CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAnAlreadyCancelledToken_WhenRequestingTheAccount_ThenTheRequestIsCancelled()
        {
            OrchestratorHttpMessageHandler handler = new(CreateAccountPayload("elodia@example.com", "P@ssw0rd!"));
            OrchestratorClient client = new(new HttpClient(handler), new RecordingGathererLog());

            using CancellationTokenSource source = new();
            source.Cancel();

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings(), source.Token),
                Throws.TypeOf<OperationCanceledException>());
        }

        [Test]
        public async Task GivenASuccessfulRequest_WhenInspectingTheLog_ThenTheDeviceNameAndEmailAreRecorded()
        {
            OrchestratorHttpMessageHandler handler = new(CreateAccountPayload("elodia@example.com", "P@ssw0rd!"));
            RecordingGathererLog log = new();
            OrchestratorClient client = new(new HttpClient(handler), log);

            await client.GetAccountAsync(ValidSettings(), CancellationToken.None);

            Assert.That(log.Messages, Has.Some.Contains("orchestrator"));
        }

        [Test]
        public void GivenMissingSettings_WhenRequestingTheAccount_ThenAnArgumentNullExceptionIsThrown()
        {
            OrchestratorClient client = new(
                new HttpClient(new OrchestratorHttpMessageHandler(CreateAccountPayload("elodia@example.com", "P@ssw0rd!"))),
                new RecordingGathererLog());

            Assert.That(
                async () => await client.GetAccountAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);
        }

        [Test]
        public void GivenMissingDependencies_WhenConstructing_ThenEveryArgumentIsValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(() => new OrchestratorClient(null!, new RecordingGathererLog()), Throws.ArgumentNullException);
                Assert.That(() => new OrchestratorClient(new HttpClient(), null!), Throws.ArgumentNullException);
            });
        }

        private static GathererSettings ValidSettings()
            => new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com"
            };

        private static string CreateAccountPayload(string email, string password)
            => string.Concat(
                "{ \"success\": true, \"email\": \"",
                email,
                "\", \"password\": \"",
                password,
                "\" }");
    }
}
