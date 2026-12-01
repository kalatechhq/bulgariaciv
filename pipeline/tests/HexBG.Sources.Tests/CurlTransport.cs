using Xunit;

namespace HexBG.Sources.Tests;

/// <summary>Groups the curl-transport tests so the PATH-shadowing legacy-TLS test never races the real-curl tests.</summary>
[CollectionDefinition("Curl transport")]
public sealed class CurlTransport;
