using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Service;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Service
{
    /// <summary>
    /// Exercises orchestrator response and request boundary cases through a real HttpClient.
    /// </summary>
    [TestFixture]
    public sealed class OrchestratorClientBoundaryIntegrationTests : IntegrationTestFixture
    {
        private OrchestratorHttpHandler handler = null!;
        private System.Net.Http.HttpClient httpClient = null!;
        private RecordingGathererLog log = null!;
        private OrchestratorClient client = null!;

        [SetUp]
        public void SetUp()
        {
            handler = new OrchestratorHttpHandler
            {
                ResponsePayload = "{\"success\":true,\"email\":\"test@example.com\",\"password\":\"Parola123!\"}"
            };
            httpClient = new System.Net.Http.HttpClient(handler);
            log = new RecordingGathererLog();
            client = new OrchestratorClient(httpClient, log);
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GivenAValidResponse_WhenRetrieving_ThenTheAccountRetrievalLogContainsTheEmail()
        {
            await client.GetAccountAsync(ValidSettings, CancellationToken.None);

            Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "EmailAddress") == "test@example.com"), Is.True);
        }

        [Test]
        public async Task GivenAValidResponse_WhenRetrieving_ThenTheRequestContainsTheDeviceQuery()
        {
            await client.GetAccountAsync(ValidSettings, CancellationToken.None);

            Assert.That(handler.Requests.Single().PathAndQuery, Does.Contain("name=honey-gain-box"));
        }

        [Test]
        public async Task GivenADeviceNameWithReservedCharacters_WhenRetrieving_ThenThePathIsEscaped()
        {
            GathererSettings settings = ValidSettings;
            settings.DeviceName = "device/name?box";

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests.Single().PathAndQuery, Does.StartWith("/Devices/device%2Fname%3Fbox"));
        }

        [Test]
        public async Task GivenAnApiKey_WhenRetrieving_ThenTheBearerHeaderUsesTheConfiguredKey()
        {
            GathererSettings settings = ValidSettings;
            settings.OrchestratorApiKey = "another-key";

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests.Single().Authorisation, Is.EqualTo("Bearer another-key"));
        }

        [TestCase("application/json")]
        [TestCase("text/json")]
        public async Task GivenAValidJsonResponseMediaType_WhenRetrieving_ThenTheCredentialsAreReturned(string mediaType)
        {
            handler.ResponseMediaType = mediaType;

            AccountCredentials credentials = await client.GetAccountAsync(ValidSettings, CancellationToken.None);

            Assert.That(credentials.EmailAddress, Is.EqualTo("test@example.com"));
        }

        [TestCase("{\"success\":true,\"email\":null,\"password\":\"Parola123!\"}")]
        [TestCase("{\"success\":true,\"email\":\"   \",\"password\":\"Parola123!\"}")]
        public void GivenAnUnusableSuccessResponse_WhenRetrieving_ThenAnInvalidOperationExceptionIsThrown(string payload)
        {
            handler.ResponsePayload = payload;

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenMalformedJsonWithAnOkStatus_WhenRetrieving_ThenTheJsonFailurePropagates()
        {
            handler.ResponsePayload = "not-json";

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings, CancellationToken.None),
                Throws.InstanceOf<System.Text.Json.JsonException>());
        }

        [Test]
        public void GivenAForbiddenResponse_WhenRetrieving_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.StatusCode = HttpStatusCode.Forbidden;

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAnAlreadyCancelledToken_WhenRetrieving_ThenTheClientChecksCancellationBeforeSending()
        {
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await client.GetAccountAsync(ValidSettings, cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public void GivenAbsentSettings_WhenRetrieving_ThenNoRequestIsSent()
        {
            Assert.That(
                async () => await client.GetAccountAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);

            Assert.That(handler.Requests, Is.Empty);
        }

        [Test]
        public async Task GivenAValidResponse_WhenRetrieving_ThenOnlyOneRequestIsSent()
        {
            await client.GetAccountAsync(ValidSettings, CancellationToken.None);

            Assert.That(handler.Requests, Has.Count.EqualTo(1));
        }
    }
}
