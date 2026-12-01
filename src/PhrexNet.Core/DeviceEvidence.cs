namespace PhrexNet.Core;

// Labels describe supplied service evidence, not verified device identity.
public static class DeviceEvidence
{
    public static string Describe(ServiceEvidence row) => (row.Port, row.Transport) switch
    {
        (443, "tcp") => "Possible HTTPS service",
        (53, "udp") or (53, "tcp") => "Possible DNS service",
        (80, "tcp") => "Possible HTTP service",
        _ => "Unclassified service"
    };
}
