using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.CloudCode;
using UnityEngine;

public static class ClassroomService
{
    public const string NoInternetConnectionMessage = "No internet connection";
    private const int TeacherClassroomLimit = 4;
    private const string TeacherClassroomLimitMessage =
        "You can have up to four classrooms. Delete one in Manage Classrooms to make room.";
    private const string CreateClassroomScriptName = "CreateClassroom";
    private const string ListTeacherClassroomsScriptName = "ListTeacherClassrooms";
    private const string JoinClassroomScriptName = "JoinClassroom";
    private const string ListPlayerClassroomsScriptName = "ListPlayerClassrooms";
    private const string LeaveClassroomScriptName = "LeaveClassroom";
    private const string GetClassroomDetailsScriptName = "GetClassroomDetails";
    private const string SetClassroomStatusScriptName = "SetClassroomStatus";
    private const string ValidateClassroomAccessScriptName = "ValidateClassroomAccess";
    private const string SubmitClassroomProgressScriptName = "SubmitClassroomProgress";
    private const string GetClassroomDashboardScriptName = "GetClassroomDashboard";
    private const string UpdateClassroomSettingsScriptName = "UpdateClassroomSettings";

    public static async Task<ClassroomOperationResult> CreateAsync(string roomName)
    {
        if (!PlayerSession.IsSignedIn ||
            PlayerSession.EffectiveRole != AccountRole.Teacher)
        {
            return ClassroomOperationResult.Failed(
                "Verified Teacher access is required.");
        }

        string trimmedRoomName = roomName?.Trim() ?? string.Empty;
        if (trimmedRoomName.Length == 0)
            return ClassroomOperationResult.Failed("Enter a classroom name.");
        if (trimmedRoomName.Length < 3 || trimmedRoomName.Length > 50)
            return ClassroomOperationResult.Failed("Use 3 to 50 characters for the classroom name.");

        TeacherClassroomListResult rooms = await GetTeacherClassroomsAsync();
        if (!rooms.Success)
        {
            return ClassroomOperationResult.Failed(
                string.Equals(rooms.Error, NoInternetConnectionMessage, StringComparison.Ordinal)
                    ? NoInternetConnectionMessage
                    : "Could not check your classroom count. Please try again.");
        }

        if (rooms.Classrooms.Count >= TeacherClassroomLimit)
            return ClassroomOperationResult.Failed(TeacherClassroomLimitMessage);

        if (IsNoInternetConnection())
            return ClassroomOperationResult.Failed(NoInternetConnectionMessage);

        try
        {
            ClassroomSummary classroom = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomSummary>(
                    CreateClassroomScriptName,
                    new Dictionary<string, object>
                    {
                        ["roomName"] = trimmedRoomName
                    });

            return classroom != null && !string.IsNullOrWhiteSpace(classroom.roomId)
                ? ClassroomOperationResult.Succeeded(classroom)
                : ClassroomOperationResult.Failed("The classroom could not be created.");
        }
        catch (Exception exception)
        {
            if (IsConnectionException(exception))
                return ClassroomOperationResult.Failed(NoInternetConnectionMessage);

            string error = exception.Message.IndexOf(
                "A Teacher may own at most four classrooms", StringComparison.OrdinalIgnoreCase) >= 0
                ? TeacherClassroomLimitMessage
                : exception.Message;
            return ClassroomOperationResult.Failed(error);
        }
    }

    public static async Task<ClassroomOperationResult> UpdateSettingsAsync(
        string roomId, string roomName, string password)
    {
        if (!PlayerSession.IsSignedIn || PlayerSession.EffectiveRole != AccountRole.Teacher)
            return ClassroomOperationResult.Failed("Verified Teacher access is required.");

        string name = roomName?.Trim() ?? string.Empty;
        string joinCode = password?.Trim().ToUpperInvariant() ?? string.Empty;
        if (name.Length < 3 || name.Length > 50)
            return ClassroomOperationResult.Failed("Use 3 to 50 characters for the classroom name.");
        if (!Regex.IsMatch(joinCode, @"\A[A-Z2-9]{6}\z"))
            return ClassroomOperationResult.Failed("Use six letters or digits 2 to 9 for the password.");
        if (IsNoInternetConnection())
            return ClassroomOperationResult.Failed(NoInternetConnectionMessage);

        try
        {
            ClassroomSettingsResponse response = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomSettingsResponse>(
                    UpdateClassroomSettingsScriptName,
                    new Dictionary<string, object>
                    {
                        ["roomId"] = roomId,
                        ["roomName"] = name,
                        ["joinCode"] = joinCode
                    });
            return response?.success == true && response.classroom != null
                ? ClassroomOperationResult.Succeeded(response.classroom)
                : ClassroomOperationResult.Failed(response?.error ?? "Classroom settings could not be saved.");
        }
        catch (Exception exception)
        {
            if (IsConnectionException(exception))
                return ClassroomOperationResult.Failed(NoInternetConnectionMessage);

            Debug.LogWarning($"Classroom settings update failed. {exception.Message}");
            return ClassroomOperationResult.Failed("Classroom settings could not be saved. Please try again.");
        }
    }

    public static async Task<TeacherClassroomListResult> GetTeacherClassroomsAsync()
    {
        if (!PlayerSession.IsSignedIn ||
            PlayerSession.EffectiveRole != AccountRole.Teacher)
        {
            return TeacherClassroomListResult.Failed(
                "Verified Teacher access is required.");
        }

        if (IsNoInternetConnection())
            return TeacherClassroomListResult.Failed(NoInternetConnectionMessage);

        try
        {
            TeacherClassroomListResponse response = await CloudCodeService.Instance
                .CallEndpointAsync<TeacherClassroomListResponse>(
                    ListTeacherClassroomsScriptName);

            return TeacherClassroomListResult.Succeeded(
                response?.rooms ?? new List<ClassroomSummary>());
        }
        catch (Exception exception)
        {
            return TeacherClassroomListResult.Failed(
                FormatServiceError(exception, "Could not load classrooms."));
        }
    }

    public static async Task<ClassroomMembership> JoinAsync(string joinCode)
    {
        if (!PlayerSession.IsSignedIn ||
            PlayerSession.EffectiveRole != AccountRole.Player)
        {
            throw new InvalidOperationException(
                "Sign in with Player access before joining a classroom.");
        }

        if (string.IsNullOrWhiteSpace(joinCode))
            throw new InvalidOperationException("Enter a classroom code.");

        if (IsNoInternetConnection())
            throw new InvalidOperationException(NoInternetConnectionMessage);

        JoinClassroomResponse response;
        try
        {
            response = await CloudCodeService.Instance
                .CallEndpointAsync<JoinClassroomResponse>(
                JoinClassroomScriptName,
                new Dictionary<string, object>
                {
                    ["joinCode"] = joinCode.Trim().ToUpperInvariant()
                });
        }
        catch (Exception exception) when (IsConnectionException(exception))
        {
            throw new InvalidOperationException(NoInternetConnectionMessage, exception);
        }
        if (response == null || !response.success || response.membership == null)
            throw new InvalidOperationException(
                response?.error ?? "The classroom could not be joined.");

        ClassroomLocalCache.AddOrUpdate(response.membership);
        return response.membership;
    }

    public static async Task<IReadOnlyList<ClassroomMembership>>
        GetPlayerClassroomsAsync()
    {
        if (!PlayerSession.IsSignedIn ||
            PlayerSession.EffectiveRole != AccountRole.Player)
        {
            throw new InvalidOperationException(
                "Player access is required to view joined classrooms.");
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
            return ClassroomLocalCache.Load();

        try
        {
            PlayerClassroomListResponse response = await CloudCodeService.Instance
                .CallEndpointAsync<PlayerClassroomListResponse>(
                    ListPlayerClassroomsScriptName);
            List<ClassroomMembership> memberships =
                response?.memberships ?? new List<ClassroomMembership>();
            ReconcileDeletedClassrooms(response?.deletedRoomIds);
            ClassroomLocalCache.Save(memberships);
            return memberships;
        }
        catch (Exception exception)
        {
            IReadOnlyList<ClassroomMembership> cached = ClassroomLocalCache.Load();
            if (cached.Count > 0)
                return cached;
            if (IsConnectionException(exception))
                throw new InvalidOperationException(NoInternetConnectionMessage, exception);
            throw;
        }
    }

    public static async Task LeaveAsync(string roomId)
    {
        if (!PlayerSession.IsSignedIn ||
            PlayerSession.EffectiveRole != AccountRole.Player)
            throw new InvalidOperationException("Player access is required.");

        if (IsNoInternetConnection())
            throw new InvalidOperationException(NoInternetConnectionMessage);

        ClassroomActionResponse response;
        try
        {
            response = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomActionResponse>(
                    LeaveClassroomScriptName,
                    new Dictionary<string, object> { ["roomId"] = roomId });
        }
        catch (Exception exception) when (IsConnectionException(exception))
        {
            throw new InvalidOperationException(NoInternetConnectionMessage, exception);
        }
        if (response == null || !response.success)
            throw new InvalidOperationException(
                response?.error ?? "The classroom could not be left.");

        if (!ClassroomLocalCache.TryDeleteRoomSave(roomId, out string deleteError))
            throw new InvalidOperationException(
                $"The classroom was left, but its local save could not be removed. {deleteError}");
        ClassroomLocalCache.Remove(roomId);
    }

    public static async Task<IReadOnlyList<ClassroomMemberSummary>>
        GetClassroomMembersAsync(string roomId)
    {
        if (IsNoInternetConnection())
            throw new InvalidOperationException(NoInternetConnectionMessage);

        ClassroomDetailsResponse response;
        try
        {
            response = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomDetailsResponse>(
                    GetClassroomDetailsScriptName,
                    new Dictionary<string, object> { ["roomId"] = roomId });
        }
        catch (Exception exception) when (IsConnectionException(exception))
        {
            throw new InvalidOperationException(NoInternetConnectionMessage, exception);
        }
        if (response == null || !response.success)
            throw new InvalidOperationException(
                response?.error ?? "The classroom roster could not be loaded.");
        return response.members ?? new List<ClassroomMemberSummary>();
    }

    public static async Task<string> SetClassroomStatusAsync(
        string roomId, string status)
    {
        if (IsNoInternetConnection())
            throw new InvalidOperationException(NoInternetConnectionMessage);

        ClassroomStatusResponse response;
        try
        {
            response = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomStatusResponse>(
                    SetClassroomStatusScriptName,
                    new Dictionary<string, object>
                    {
                        ["roomId"] = roomId,
                        ["status"] = status
                    });
        }
        catch (Exception exception) when (IsConnectionException(exception))
        {
            throw new InvalidOperationException(NoInternetConnectionMessage, exception);
        }
        if (response == null || !response.success)
            throw new InvalidOperationException(
                response?.error ?? "The classroom status could not be changed.");
        return response.status;
    }

    public static async Task<ClassroomAccessResponse> ValidateAccessAsync(string roomId)
    {
        if (IsNoInternetConnection())
            return new ClassroomAccessResponse
            {
                success = true,
                status = "OfflineCached"
            };

        try
        {
            ClassroomAccessResponse response = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomAccessResponse>(
                    ValidateClassroomAccessScriptName,
                    new Dictionary<string, object> { ["roomId"] = roomId });
            return response ?? new ClassroomAccessResponse
            {
                success = false,
                error = "Classroom access could not be verified."
            };
        }
        catch (Exception exception) when (IsConnectionException(exception))
        {
            return new ClassroomAccessResponse
            {
                success = true,
                status = "OfflineCached"
            };
        }
    }

    public static async Task<ClassroomActionResponse> SubmitProgressAsync(
        string roomId,
        string progressJson)
    {
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            return new ClassroomActionResponse
            {
                success = false,
                error = "Classroom progress will sync when an internet connection is available."
            };
        }

        try
        {
            ClassroomActionResponse response = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomActionResponse>(
                    SubmitClassroomProgressScriptName,
                    new Dictionary<string, object>
                    {
                        ["roomId"] = roomId,
                        ["progressJson"] = progressJson
                    });
            return response ?? new ClassroomActionResponse
            {
                success = false,
                error = "Classroom progress could not be synchronized."
            };
        }
        catch (Exception exception)
        {
            return new ClassroomActionResponse
            {
                success = false,
                error = FormatServiceError(exception, "Classroom progress could not be synchronized.")
            };
        }
    }

    public static async Task<ClassroomDashboardResponse> GetDashboardAsync(string roomId)
    {
        if (!PlayerSession.IsSignedIn ||
            PlayerSession.EffectiveRole != AccountRole.Teacher)
        {
            return new ClassroomDashboardResponse
            {
                success = false,
                error = "Verified Teacher access is required."
            };
        }

        if (IsNoInternetConnection())
        {
            return new ClassroomDashboardResponse
            {
                success = false,
                error = NoInternetConnectionMessage
            };
        }

        try
        {
            ClassroomDashboardResponse response = await CloudCodeService.Instance
                .CallEndpointAsync<ClassroomDashboardResponse>(
                    GetClassroomDashboardScriptName,
                    new Dictionary<string, object> { ["roomId"] = roomId });
            return response ?? new ClassroomDashboardResponse
            {
                success = false,
                error = "The classroom dashboard could not be loaded."
            };
        }
        catch (Exception exception)
        {
            return new ClassroomDashboardResponse
            {
                success = false,
                error = FormatServiceError(exception, "The classroom dashboard could not be loaded.")
            };
        }
    }

    public static bool IsNoInternetConnection()
    {
        return Application.internetReachability == NetworkReachability.NotReachable;
    }

    public static bool IsConnectionException(Exception exception)
    {
        for (Exception current = exception; current != null; current = current.InnerException)
        {
            if (current is WebException || current is HttpRequestException)
                return true;

            string message = current.Message;
            if (string.IsNullOrWhiteSpace(message))
                continue;

            if (message.IndexOf("NoInternetConnection", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("Cannot connect to destination host", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("Cannot resolve destination host", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("Unable to complete SSL connection", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("NameResolutionFailure", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("Request timeout", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("Failed to connect", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("Network is unreachable", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    public static string FormatServiceError(Exception exception, string fallbackMessage)
    {
        if (IsNoInternetConnection() || IsConnectionException(exception))
            return NoInternetConnectionMessage;

        return string.IsNullOrWhiteSpace(exception?.Message)
            ? fallbackMessage
            : exception.Message;
    }

    private static void ReconcileDeletedClassrooms(
        IReadOnlyCollection<string> deletedRoomIds)
    {
        if (deletedRoomIds == null)
            return;

        foreach (string roomId in deletedRoomIds)
        {
            if (string.IsNullOrWhiteSpace(roomId))
                continue;

            if (!ClassroomLocalCache.TryDeleteRoomSave(roomId, out string error))
                Debug.LogWarning($"Deleted classroom save cleanup failed: {error}");
            ClassroomLocalCache.Remove(roomId);
        }
    }
}
