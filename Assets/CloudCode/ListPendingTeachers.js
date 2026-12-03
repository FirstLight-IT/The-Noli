const { DataApi } = require("@unity-services/cloud-save-1.4");

// This endpoint has no client parameters.

const PROFILE_KEY = "account_profile";
const TEACHER_REQUEST_STATUS_KEY = "teacher_request_status";
const TEACHER_STATUSES = ["Pending", "AwaitingEmailConfirmation", "Verified", "Rejected"];
const PAGE_SIZE = 100;

module.exports = async ({ context }) => {
  const cloudSave = new DataApi(context);
  const librarianProfile = await loadProfile(
    cloudSave,
    context.projectId,
    context.playerId
  );

  if (
    !librarianProfile ||
    librarianProfile.role !== "Librarian" ||
    librarianProfile.effectiveRole !== "Librarian"
  ) {
    throw new Error("Only a verified Librarian may view Teacher requests.");
  }

  const requestsByAccountId = new Map();
  for (const status of TEACHER_STATUSES) {
    for (let offset = 0; ; offset += PAGE_SIZE) {
      const results = await queryByStatus(cloudSave, context.projectId, status, offset);
      for (const result of results) {
        const accountId = result.id || result.playerId;
        const profile = result.data?.find(item => item.key === PROFILE_KEY)?.value;
        if (accountId && profile?.role === "Teacher" &&
            TEACHER_STATUSES.includes(profile.teacherVerificationStatus)) {
          requestsByAccountId.set(accountId, {
            accountId,
            username: profile.username,
            inGameName: profile.inGameName,
            fullName: profile.fullName,
            schoolEmail: profile.schoolEmail,
            teacherVerificationStatus: profile.teacherVerificationStatus,
            submittedAtUtc: profile.createdAtUtc || ""
          });
        }
      }
      if (results.length < PAGE_SIZE) {
        break;
      }
    }
  }

  const requests = Array.from(requestsByAccountId.values());

  requests.sort((left, right) =>
    String(right.submittedAtUtc).localeCompare(String(left.submittedAtUtc))
  );
  return { requests };
};

async function queryByStatus(cloudSave, projectId, status, offset) {
  const query = {
    fields: [
      {
        asc: true,
        key: TEACHER_REQUEST_STATUS_KEY,
        op: "EQ",
        value: status
      }
    ],
    returnKeys: [PROFILE_KEY],
    offset,
    limit: PAGE_SIZE
  };

  const response = await cloudSave.queryProtectedPlayerData(projectId, query);
  return response.data.results || [];
}

async function loadProfile(cloudSave, projectId, playerId) {
  const response = await cloudSave.getProtectedItems(
    projectId,
    playerId,
    [PROFILE_KEY]
  );

  return response.data.results.length > 0
    ? response.data.results[0].value
    : null;
}
