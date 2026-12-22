namespace Csag.DotNet.Console.CheckFixture
{
    using CommandLine;

    /// <summary>
    /// The options of the echo command. The verb is not the default verb.
    /// </summary>
    [Verb("echo")]
    public class EchoOptions
    {
        /// <summary>
        /// Gets or sets the message.
        /// </summary>
        [Value(0)]
        public string? Message { get; set; }
    }
}
