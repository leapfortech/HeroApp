using System;

public class OnboardingRequest
{
    public long AppUserId { get; set; }
    public Identity Identity { get; set; }
    public LocalityRequest LocalityRequest { get; set; }
    public String Portrait { get; set; }

    public OnboardingRequest()
    {
    }

    public OnboardingRequest(long appUserId, Identity identity, LocalityRequest localityRequest, String portrait)
    {
        AppUserId = appUserId;
        Identity = identity;
        LocalityRequest = localityRequest;
        Portrait = portrait;
    }
}
