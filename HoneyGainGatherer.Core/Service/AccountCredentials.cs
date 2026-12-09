namespace HoneyGainGatherer.Core.Service
{
    /// <summary>
    /// Contains the HoneyGain account credentials returned for a gatherer.
    /// </summary>
    public sealed class AccountCredentials
    {
        /// <summary>
        /// Gets the account e-mail address.
        /// </summary>
        public string EmailAddress { get; }

        /// <summary>
        /// Gets the account password.
        /// </summary>
        public string Password { get; }

        /// <summary>
        /// Initialises a new instance of the <see cref="AccountCredentials"/> class.
        /// </summary>
        /// <param name="emailAddress">The account e-mail address.</param>
        /// <param name="password">The account password.</param>
        public AccountCredentials(string emailAddress, string password)
        {
            EmailAddress = emailAddress;
            Password = password;
        }
    }
}
