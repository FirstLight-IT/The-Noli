const { DataApi } = require("@unity-services/cloud-save-1.4");

const SETTINGS_ID = "classroom-settings";
const SETTINGS_KEY = "rooms";

module.exports = async ({ params, context }) => {
  const roomId = clean(params.roomId);
  const roomName = clean(params.roomName);
  const joinCode = clean(params.joinCode).toUpperCase();
  if (!/^[A-Za-z0-9_-]{1,100}$/.test(roomId)) return failed("The classroom could not be found.");
  if (roomName.length < 3 || roomName.length > 50)
    return failed("Use 3 to 50 characters for the classroom name.");
  if (!/^[A-Z2-9]{6}$/.test(joinCode))
    return failed("Use six letters or digits 2 to 9 for the password.");

  const { projectId, playerId } = context;
  const cloudSave = new DataApi(context);
  const profiles = await cloudSave.getProtectedItems(projectId, playerId, ["account_profile"]);
  const profile = profiles.data.results.find(item => item.key === "account_profile")?.value;
  if (profile?.role !== "Teacher" || profile.teacherVerificationStatus !== "Verified")
    return failed("Verified Teacher access is required.");

  const room = (await readItem(cloudSave, projectId, "classroom_" + roomId, "room"))?.value;
  if (!room || room.teacherAccountId !== playerId || ["Deleted", "Archived"].includes(room.status))
    return failed("The classroom could not be found.");

  for (let attempt = 0; attempt < 5; attempt++) {
    const settings = await readItem(cloudSave, projectId, SETTINGS_ID, SETTINGS_KEY);
    if (!settings?.writeLock || !settings.value ||
        typeof settings.value !== "object" || Array.isArray(settings.value))
      return failed("Classroom settings are temporarily unavailable. Please try again.");

    const rooms = settings.value;
    const current = rooms[roomId];
    if ((current?.roomName || room.roomName) === roomName &&
        (current?.joinCode || room.joinCode) === joinCode) break;

    const legacy = (await readItem(cloudSave, projectId, "classroom_code_" + joinCode, "room_id"))?.value;
    if ((legacy && legacy !== roomId) || Object.entries(rooms).some(
      ([id, value]) => id !== roomId && value.joinCode === joinCode
    )) return failed("That classroom password is already in use.");

    try {
      await cloudSave.setPrivateCustomItem(projectId, SETTINGS_ID, {
        key: SETTINGS_KEY,
        value: { ...rooms, [roomId]: { roomName, joinCode } },
        writeLock: settings.writeLock
      });
      break;
    } catch (error) {
      if (error.response?.status !== 409) throw error;
      if (attempt === 4) return failed("Classroom settings changed. Please try again.");
    }
  }

  return {
    success: true, error: "",
    classroom: { roomId, roomName, joinCode, status: room.status, createdAtUtc: room.createdAtUtc }
  };
};

async function readItem(cloudSave, projectId, customId, key) {
  try {
    const response = await cloudSave.getPrivateCustomItems(projectId, customId);
    return response.data.results.find(item => item.key === key);
  } catch (error) {
    if (error.response?.status === 404) return undefined;
    throw error;
  }
}

function clean(value) { return typeof value === "string" ? value.trim() : ""; }
function failed(error) { return { success: false, error }; }

module.exports.params = {
  roomId: { type: "String", required: true },
  roomName: { type: "String", required: true },
  joinCode: { type: "String", required: true }
};
