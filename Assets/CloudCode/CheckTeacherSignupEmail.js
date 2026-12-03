const { DataApi } = require("@unity-services/cloud-save-1.4");

const REGISTRY_ID = "teacher-email-registry";
const REGISTRY_KEY = "accounts";
const PROFILE_KEY = "account_profile";
const REGISTRATION_UNAVAILABLE = "Teacher registration is temporarily unavailable. Please try again.";

module.exports = async ({ params, context }) => {
  const schoolEmail = typeof params.schoolEmail === "string"
    ? params.schoolEmail.trim().toLowerCase()
    : "";
  if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(schoolEmail)) {
    throw new Error("Teacher registration requires a valid email address.");
  }

  const cloudSave = new DataApi(context);
  const response = await cloudSave.getPrivateCustomItems(context.projectId, REGISTRY_ID)
    .catch(error => {
      if (error.response?.status === 404) {
        throw new Error(REGISTRATION_UNAVAILABLE);
      }
      throw error;
    });
  const registry = response.data.results.find(({ key }) => key === REGISTRY_KEY);
  if (!registry?.writeLock || !registry.value ||
      typeof registry.value !== "object" || Array.isArray(registry.value)) {
    throw new Error(REGISTRATION_UNAVAILABLE);
  }

  const accounts = registry.value;
  if (!Object.prototype.hasOwnProperty.call(accounts, schoolEmail)) {
    return { inUse: false };
  }

  // A reservation without a profile can belong to a signup that needs to be retried.
  // CreateAccountProfile still checks the reservation owner when claiming the email.
  const owner = accounts[schoolEmail];
  if (typeof owner !== "string" || !owner) {
    throw new Error(REGISTRATION_UNAVAILABLE);
  }
  const profile = await cloudSave.getProtectedItems(context.projectId, owner, [PROFILE_KEY])
    .catch(error => {
      if (error.response?.status === 404) {
        return { data: { results: [] } };
      }
      throw error;
    });
  return { inUse: profile.data.results.some(({ key }) => key === PROFILE_KEY) };
};

module.exports.params = {
  schoolEmail: { type: "String", required: true }
};
