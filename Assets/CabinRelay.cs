using System;
using System.Threading.Tasks;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

internal static class CabinRelay
{
    const string ConnectionType = "dtls";

    public static async Task<(RelayServerData Data, string Code)> Host(int guestSlots)
    {
        await SignIn();
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(guestSlots);
        string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        return (AllocationUtils.ToRelayServerData(allocation, ConnectionType), code);
    }

    public static async Task<RelayServerData> Join(string code)
    {
        await SignIn();
        JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
        return AllocationUtils.ToRelayServerData(allocation, ConnectionType);
    }

    static async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    public static string DescribeFailure(Exception error, bool joining = false) => error switch
    {
        RelayServiceException { Reason: RelayExceptionReason.JoinCodeNotFound or RelayExceptionReason.AllocationNotFound }
            => "That session has ended or the code is incorrect. Ask the host for their current code.",
        RelayServiceException { Reason: RelayExceptionReason.InvalidRequest or RelayExceptionReason.InvalidArgument } when joining
            => "That join code is invalid. Check it with the host.",
        RelayServiceException { Reason: RelayExceptionReason.InactiveProject or RelayExceptionReason.Forbidden }
            => "Unity Relay is unavailable for this project. Check Relay in the Unity Dashboard.",
        RelayServiceException { Reason: RelayExceptionReason.PaymentRequired }
            => "Unity Relay could not start. Check the project's Unity Gaming Services usage and billing.",
        RelayServiceException relay
            => $"Unity Relay request failed ({relay.Reason}). Try again.",
        RequestFailedException request
            => $"Unity services connection failed (error {request.ErrorCode}). Try again.",
        _ => "Could not start online play. Try again."
    };
}
