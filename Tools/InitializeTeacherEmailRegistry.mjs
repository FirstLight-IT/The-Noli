const REGISTRY_KEY = "accounts";

async function main() {
  const [projectId, environmentId] = process.argv.slice(2);
  const { UGS_SERVICE_KEY_ID, UGS_SERVICE_SECRET_KEY } = process.env;
  if (!projectId || !environmentId || !UGS_SERVICE_KEY_ID || !UGS_SERVICE_SECRET_KEY) {
    throw new Error("Supply the Unity project and environment IDs and set UGS_SERVICE_KEY_ID and UGS_SERVICE_SECRET_KEY.");
  }

  const project = encodeURIComponent(projectId);
  const environment = encodeURIComponent(environmentId);
  const base = `https://services.api.unity.com/cloud-save/v1/data/projects/${project}/environments/${environment}`;
  const registryUrl = `${base}/custom/teacher-email-registry/private/items`;
  const authorization = `Basic ${Buffer.from(`${UGS_SERVICE_KEY_ID}:${UGS_SERVICE_SECRET_KEY}`).toString("base64")}`;

  async function request(url, method = "GET", body) {
    for (let attempt = 0; attempt < 5; attempt += 1) {
      const response = await fetch(url, {
        method,
        headers: { Authorization: authorization, "Content-Type": "application/json" },
        body: body === undefined ? undefined : JSON.stringify(body),
        redirect: "error",
        signal: AbortSignal.timeout(15000)
      });
      if (response.ok) {
        return response.json();
      }
      if (method === "GET" && response.status === 404) {
        return null;
      }
      if (method === "GET" && (response.status === 429 || response.status >= 500) && attempt < 4) {
        await response.body?.cancel();
        await new Promise(resolve => setTimeout(resolve, 1000 * (attempt + 1)));
        continue;
      }
      throw new Error(`Cloud Save request failed with HTTP ${response.status}.`);
    }
  }

  async function registryExists() {
    const result = await request(`${registryUrl}?keys=${REGISTRY_KEY}`);
    return result?.results.some(item => item.key === REGISTRY_KEY) ?? false;
  }

  if (await registryExists()) {
    console.log("The Teacher email registry is already initialized.");
    return;
  }

  const accounts = new Map();
  let duplicateCount = 0;
  const playersUrl = new URL(`${base}/players?limit=100`);
  do {
    const page = await request(playersUrl);
    for (const player of page.results) {
      if (player.accessClasses?.protected?.numKeys === 0) {
        continue;
      }
      const id = encodeURIComponent(player.id);
      const items = await request(`${base}/players/${id}/protected/items?keys=account_profile`);
      const profile = items?.results.find(item => item.key === "account_profile")?.value;
      const schoolEmail = typeof profile?.schoolEmail === "string"
        ? profile.schoolEmail.trim().toLowerCase()
        : "";
      if (profile?.role === "Teacher" && schoolEmail) {
        if (accounts.has(schoolEmail)) {
          duplicateCount += 1;
        } else {
          accounts.set(schoolEmail, player.id);
        }
      }
    }

    const next = page.links?.next;
    if (!next) {
      break;
    }
    const after = new URL(next, playersUrl).searchParams.get("start");
    if (!after || after === playersUrl.searchParams.get("start")) {
      throw new Error("Cloud Save returned an invalid player list continuation.");
    }
    playersUrl.searchParams.set("start", after);
  } while (true);

  if (await registryExists()) {
    throw new Error("The Teacher email registry was initialized while this import was running.");
  }

  await request(registryUrl, "POST", {
    key: REGISTRY_KEY,
    value: Object.fromEntries(accounts)
  });
  console.log(`Imported ${accounts.size} unique Teacher emails. Existing duplicate profiles: ${duplicateCount}.`);
}

main().catch(error => {
  console.error(error.message);
  process.exitCode = 1;
});
