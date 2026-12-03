const { DataApi } = require("@unity-services/cloud-save-1.4");

const PROFILE_KEY = "account_profile";
const TEACHER_REQUEST_STATUS_KEY = "teacher_request_status";
const TEACHER_EMAIL_REGISTRY_ID = "teacher-email-registry";
const TEACHER_EMAIL_REGISTRY_KEY = "accounts";
const TEACHER_EMAIL_IN_USE = "That school email is already in use. Sign in to your existing Teacher account.";
const TEACHER_REGISTRATION_UNAVAILABLE = "Teacher registration is temporarily unavailable. Please try again.";

module.exports = async ({ params, context, logger }) => {
  const username = clean(params.username);
  const inGameName = clean(params.inGameName);
  const requestedRole = clean(params.requestedRole).toLowerCase();
  const fullName = clean(params.fullName);
  const schoolEmail = clean(params.schoolEmail).toLowerCase();

  if (!username || !inGameName) {
    throw new Error("Username and in-game name are required.");
  }

  if (requestedRole !== "player" && requestedRole !== "teacher") {
    throw new Error("Only Player or Teacher registration is allowed.");
  }

  if (requestedRole === "teacher") {
    if (!fullName) {
      throw new Error("A full name is required for Teacher registration.");
    }

    if (!isValidEmail(schoolEmail)) {
      throw new Error("Teacher registration requires a valid email address.");
    }
  }

  const cloudSave = new DataApi(context);
  const existing = await cloudSave.getProtectedItems(
    context.projectId,
    context.playerId,
    [PROFILE_KEY]
  );

  if (existing.data.results.length > 0) {
    return existing.data.results[0].value;
  }

  const profile = {
    accountId: context.playerId,
    username,
    inGameName,
    role: requestedRole === "teacher" ? "Teacher" : "Player",
    teacherVerificationStatus:
      requestedRole === "teacher" ? "Pending" : "NotApplicable",
    effectiveRole: "Player",
    fullName: requestedRole === "teacher" ? fullName : "",
    schoolEmail: requestedRole === "teacher" ? schoolEmail : "",
    emailConfirmationStatus:
      requestedRole === "teacher" ? "NotRequested" : "NotApplicable",
    createdAtUtc: new Date().toISOString()
  };

  if (requestedRole === "teacher") {
    await claimTeacherEmail(cloudSave, context, schoolEmail);
    await cloudSave.setProtectedItemBatch(context.projectId, context.playerId, {
      data: [
        { key: PROFILE_KEY, value: profile },
        { key: TEACHER_REQUEST_STATUS_KEY, value: "Pending" }
      ]
    });
  } else {
    await cloudSave.setProtectedItem(context.projectId, context.playerId, {
      key: PROFILE_KEY,
      value: profile
    });
  }

  logger.info("Created The Noli account profile.", {
    playerId: context.playerId,
    requestedRole
  });

  return profile;
};

async function claimTeacherEmail(cloudSave, { projectId, playerId }, schoolEmail) {
  // An administrator seeds this item with existing profiles before opening registration.
  // Every registration uses its write lock so simultaneous claims cannot both succeed.
  for (let attempt = 0; attempt < 5; attempt += 1) {
    const response = await cloudSave.getPrivateCustomItems(projectId, TEACHER_EMAIL_REGISTRY_ID)
      .catch(error => {
        if (error.response?.status === 404) {
          throw new Error(TEACHER_REGISTRATION_UNAVAILABLE);
        }
        throw error;
      });
    const registry = response.data.results.find(({ key }) => key === TEACHER_EMAIL_REGISTRY_KEY);
    if (!registry?.writeLock || !registry.value ||
        typeof registry.value !== "object" || Array.isArray(registry.value)) {
      throw new Error(TEACHER_REGISTRATION_UNAVAILABLE);
    }

    const accounts = registry.value;
    if (Object.prototype.hasOwnProperty.call(accounts, schoolEmail)) {
      if (accounts[schoolEmail] === playerId) {
        return;
      }
      throw new Error(TEACHER_EMAIL_IN_USE);
    }

    if (Object.values(accounts).includes(playerId)) {
      throw new Error("Use the same school email to finish your Teacher registration.");
    }

    try {
      await cloudSave.setPrivateCustomItem(projectId, TEACHER_EMAIL_REGISTRY_ID, {
        key: TEACHER_EMAIL_REGISTRY_KEY,
        value: { ...accounts, [schoolEmail]: playerId },
        writeLock: registry.writeLock
      });
      return;
    } catch (error) {
      if (error.response?.status !== 409) {
        throw error;
      }
    }
  }

  throw new Error(TEACHER_REGISTRATION_UNAVAILABLE);
}

function clean(value) {
  return typeof value === "string" ? value.trim() : "";
}

function isValidEmail(value) {
  return /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(value);
}

module.exports.params = {
  username: { type: "String", required: true },
  inGameName: { type: "String", required: true },
  requestedRole: { type: "String", required: true },
  fullName: { type: "String", required: false },
  schoolEmail: { type: "String", required: false }
};
