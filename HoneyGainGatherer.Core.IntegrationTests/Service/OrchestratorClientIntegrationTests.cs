using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGainGatherer.Core.Configuration;
using HoneyGainGatherer.Core.IntegrationTests.TestUtilities;
using HoneyGainGatherer.Core.Service;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the orchestrator account retrieval over the real HTTP pipeline against a scripted handler.
    /// </summary>
    [TestFixture]
    public sealed class OrchestratorClientIntegrationTests : IntegrationTestFixture
    {
        private const string SuccessfulPayload =
            "{\"success\":true,\"message\":\"Fetched\",\"code\":\"FETCHED\"," +
            "\"email\":\"test@example.com\",\"password\":\"Parola123!\"}";

        private OrchestratorHttpHandler handler = null!;
        private HttpClient httpClient = null!;
        private RecordingGathererLog log = null!;
        private OrchestratorClient client = null!;
        private GathererSettings settings = null!;

        [SetUp]
        public void SetUp()
        {
            handler = new OrchestratorHttpHandler { ResponsePayload = SuccessfulPayload };
            httpClient = new HttpClient(handler);
            log = new RecordingGathererLog();
            client = new OrchestratorClient(httpClient, log);
            settings = CreateSettings();
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GivenAValidAccount_WhenRetrieving_ThenTheCredentialsAreReturned()
        {
            AccountCredentials credentials = await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(credentials.EmailAddress, Is.EqualTo("test@example.com"));
                Assert.That(credentials.Password, Is.EqualTo("Parola123!"));
            });
        }

        [Test]
        public async Task GivenAValidAccount_WhenRetrieving_ThenTheDeviceEndpointIsAddressedOverHttps()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            OrchestratorHttpRequestSnapshot request = handler.Requests[0];

            Assert.Multiple(() =>
            {
                Assert.That(handler.Requests, Has.Count.EqualTo(1));
                Assert.That(request.Method, Is.EqualTo("GET"));
                Assert.That(request.Host, Is.EqualTo("test.url.com"));
                Assert.That(request.PathAndQuery, Does.StartWith("/Devices/honey-gain-box"));
            });
        }

        [Test]
        public async Task GivenADeviceName_WhenRetrieving_ThenTheRequestCarriesTheBearerApiKey()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests[0].Authorisation, Is.EqualTo("Bearer Test1234!"));
        }

        [Test]
        public async Task GivenADeviceName_WhenRetrieving_ThenTheClientIdentifierHeaderIsSent()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests[0].ClientId, Is.EqualTo("HoneyGainGathererAndroid"));
        }

        [Test]
        public async Task GivenADeviceName_WhenRetrieving_ThenAWellFormedRequestIdentifierIsSent()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(Guid.TryParse(handler.Requests[0].RequestId, out _), Is.True);
        }

        [Test]
        public async Task GivenADeviceName_WhenRetrieving_ThenANonEmptyTimestampIsSent()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests[0].Timestamp, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public async Task GivenADeviceNameWithSpaces_WhenRetrieving_ThenTheEndpointEscapesTheName()
        {
            settings.DeviceName = "honey gain box";

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests[0].PathAndQuery, Does.StartWith("/Devices/honey%20gain%20box"));
        }

        [Test]
        public async Task GivenADeviceName_WhenRetrieving_ThenTheDeviceNameIsAlsoSentAsAQueryParameter()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Requests[0].PathAndQuery, Does.Contain("name=honey-gain-box"));
        }

        [Test]
        public async Task GivenAValidAccount_WhenRetrieving_ThenTheDeviceNameAndEmailAreLogged()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            string? deviceName = log.Entries
                .Select(entry => GetDetailValue(entry, "DeviceName"))
                .FirstOrDefault(value => value is not null);

            Assert.Multiple(() =>
            {
                Assert.That(deviceName, Is.EqualTo("honey-gain-box"));
                Assert.That(log.Entries.Any(entry => GetDetailValue(entry, "EmailAddress") == "test@example.com"), Is.True);
                Assert.That(log.Entries.Any(entry => entry.Operation.Name == "AccountRetrieval"), Is.True);
            });
        }

        [Test]
        public async Task GivenAValidAccount_WhenRetrieving_ThenTheSuccessIsLoggedTwiceForRequestAndResponse()
        {
            await client.GetAccountAsync(settings, CancellationToken.None);

            int accountLines = 0;

            foreach (RecordedLogEntry entry in log.Entries)
            {
                if (entry.Operation.Name == "AccountRetrieval")
                {
                    accountLines++;
                }
            }

            Assert.That(accountLines, Is.EqualTo(2));
        }

        [Test]
        public void GivenAnUnauthorisedResponse_WhenRetrieving_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.StatusCode = HttpStatusCode.Unauthorized;
            handler.ResponsePayload = "{\"success\":false,\"message\":\"Denied\",\"code\":\"UNAUTHORISED\"}";

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAServerError_WhenRetrieving_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.StatusCode = HttpStatusCode.InternalServerError;
            handler.ResponsePayload = "{\"success\":false,\"message\":\"Boom\",\"code\":\"INTERNAL_SERVER_ERROR\"}";

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAnErrorResponseWithoutABody_WhenRetrieving_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.StatusCode = HttpStatusCode.NotFound;
            handler.ResponsePayload = string.Empty;

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [TestCase("{\"success\":true,\"code\":\"FETCHED\",\"password\":\"Parola123!\"}")]
        [TestCase("{\"success\":true,\"code\":\"FETCHED\",\"email\":\"test@example.com\"}")]
        [TestCase("{\"success\":true,\"code\":\"FETCHED\",\"email\":\"   \",\"password\":\"   \"}")]
        public void GivenAnIncompleteAccount_WhenRetrieving_ThenAnInvalidOperationExceptionIsThrown(string payload)
        {
            handler.ResponsePayload = payload;

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAHandlerFailure_WhenRetrieving_ThenTheExceptionPropagates()
        {
            handler.ExceptionToThrow = new HttpRequestException("orchestrator unreachable");

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<HttpRequestException>());
        }

        [Test]
        public void GivenACancelledToken_WhenRetrieving_ThenTheCancellationIsObserved()
        {
            using CancellationTokenSource cancellationSource = new();
            cancellationSource.Cancel();

            Assert.That(
                async () => await client.GetAccountAsync(settings, cancellationSource.Token),
                Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public void GivenAbsentSettings_WhenRetrieving_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                async () => await client.GetAccountAsync(null!, CancellationToken.None),
                Throws.ArgumentNullException);

        [Test]
        public void GivenAbsentDependencies_WhenConstructing_ThenEachArgumentIsValidated()
        {
            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new OrchestratorClient(null!, log),
                    Throws.ArgumentNullException);
                Assert.That(
                    () => new OrchestratorClient(httpClient, null!),
                    Throws.ArgumentNullException);
            });
        }

        private static GathererSettings CreateSettings()
            => new()
            {
                DeviceName = "honey-gain-box",
                OrchestratorApiKey = "Test1234!",
                OrchestratorUrl = "https://test.url.com"
            };
    }
}