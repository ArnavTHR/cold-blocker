const RULE_ID = 1;

const HOST_NAME = "com.coldblocker.bridge";

const QUICK_DOMAINS = [
    "youtube.com",
    "youtu.be",
    "instagram.com",
    "x.com",
    "discord.com"
];

let nativePort = null;

let desktopState = null;

let updateQueue = Promise.resolve();


// Apply website blocking rules

async function enableBlocking(domains, badge) {

    const uniqueDomains = [...new Set(domains)];

    if (uniqueDomains.length === 0) {

        await disableBlocking();

        return;
    }

    await chrome.declarativeNetRequest.updateSessionRules({

        removeRuleIds: [RULE_ID],

        addRules: [
            {
                id: RULE_ID,

                priority: 1,

                action: {
                    type: "block"
                },

                condition: {

                    requestDomains: uniqueDomains,

                    resourceTypes: [
                        "main_frame",
                        "sub_frame"
                    ]
                }
            }
        ]
    });

    await chrome.action.setBadgeText({
        text: badge
    });

    await chrome.action.setBadgeBackgroundColor({
        color: "#25855A"
    });

    await protectExistingTabs();
}


// Remove website blocking rules

async function disableBlocking() {

    await chrome.declarativeNetRequest.updateSessionRules({
        removeRuleIds: [RULE_ID]
    });

    await chrome.action.setBadgeText({
        text: ""
    });
}


// Check whether desktop session is active

function desktopIsActive() {

    return (
        desktopState !== null &&
        desktopState.active === true &&
        desktopState.endsAt > Date.now()
    );
}


// Synchronize all blocking rules

async function refreshBlocking() {

    if (desktopIsActive()) {

        await chrome.alarms.clear("quick-end");

        await chrome.alarms.create("desktop-end", {
            when: desktopState.endsAt
        });

        const domains = desktopState.websites.filter(
            domain =>
                typeof domain === "string" &&
                domain.length <= 253 &&
                /^[a-z0-9.-]+$/i.test(domain)
        );

        await enableBlocking(domains, "APP");

        return;
    }

    await chrome.alarms.clear("desktop-end");

    const quickAlarm =
        await chrome.alarms.get("quick-end");

    if (
        quickAlarm &&
        quickAlarm.scheduledTime > Date.now()
    ) {

        await enableBlocking(QUICK_DOMAINS, "1m");

    } else {

        await disableBlocking();
    }
}


// Process updates sequentially

function enqueue(operation) {

    updateQueue = updateQueue
        .then(operation)
        .catch(async error => {

            console.error("ColdBlocker error:", error);

            await disableBlocking();

            await chrome.action.setBadgeText({
                text: "ERR"
            });
        });
}


// Connect to our C# native messaging bridge

function connectBridge() {

    if (nativePort !== null) {
        return;
    }

    const port = chrome.runtime.connectNative(
        HOST_NAME
    );

    nativePort = port;

    port.onMessage.addListener(state => {

        if (nativePort !== port) {
            return;
        }

        enqueue(async () => {

            if (
                state.active === true &&
                Number.isFinite(state.endsAt) &&
                Array.isArray(state.websites)
            ) {

                desktopState = state;

            } else {

                desktopState = null;
            }

            await refreshBlocking();
        });
    });

    port.onDisconnect.addListener(() => {

        const error = chrome.runtime.lastError;

        if (error) {

            console.error(
                "Bridge disconnected:",
                error.message
            );
        }

        if (nativePort !== port) {
            return;
        }

nativePort = null;

// Preserve the existing timed restriction
// during temporary bridge interruptions.

enqueue(async () => {

    if (desktopIsActive()) {

        await chrome.action.setBadgeText({
            text: "SYNC"
        });

        await chrome.action.setBadgeBackgroundColor({
            color: "#B7791F"
        });

        return;
    }

    await refreshBlocking();
});

// Attempt reconnection after 30 seconds.

chrome.alarms.create("reconnect", {
    delayInMinutes: 0.5
});
    });
}


// Standalone one-minute blocking

chrome.action.onClicked.addListener(() => {

    enqueue(async () => {

        if (desktopIsActive()) {

            console.log(
                "Desktop focus session is active."
            );

            return;
        }

        const quickAlarm =
            await chrome.alarms.get("quick-end");

        if (
            quickAlarm &&
            quickAlarm.scheduledTime > Date.now()
        ) {

            await chrome.alarms.clear("quick-end");

        } else {

            await chrome.alarms.create("quick-end", {
                delayInMinutes: 1
            });
        }

        await refreshBlocking();
    });
});


// Handle expiration and reconnection

chrome.alarms.onAlarm.addListener(alarm => {

    if (alarm.name === "reconnect") {

        connectBridge();

        return;
    }

    if (
        alarm.name === "desktop-end" ||
        alarm.name === "quick-end"
    ) {

        enqueue(refreshBlocking);
    }
});


// Connect when Chrome starts

chrome.runtime.onStartup.addListener(
    connectBridge
);

chrome.runtime.onInstalled.addListener(
    connectBridge
);

connectBridge();

// ==========================================
// ColdBlocker - Tab protection
// ==========================================

const PROTECTION_RULE_ID = 1;

function isMatchingDomain(hostname, domain) {

    return (
        hostname === domain ||
        hostname.endsWith("." + domain)
    );
}

function isYouTubeDomain(hostname) {

    const youtubeDomains = [
        "youtube.com",
        "youtu.be",
        "youtube-nocookie.com"
    ];

    return youtubeDomains.some(domain =>
        isMatchingDomain(hostname, domain)
    );
}

async function protectTab(tabId) {

    try {

        const rules =
            await chrome.declarativeNetRequest
                .getSessionRules();

        const blockingRule = rules.find(rule =>
            rule.id === PROTECTION_RULE_ID &&
            rule.action.type === "block"
        );

        if (!blockingRule) {
            return;
        }

        const domains =
            blockingRule.condition.requestDomains ?? [];

        const tab = await chrome.tabs.get(tabId);

        if (!tab.url) {
            return;
        }

        const url = new URL(tab.url);

        if (
            url.protocol !== "https:" &&
            url.protocol !== "http:"
        ) {
            return;
        }

        const hostname = url.hostname
            .toLowerCase()
            .replace(/\.$/, "");

        if (!isYouTubeDomain(hostname)) {
            return;
        }

        const shouldBlock = domains.some(domain =>
            isMatchingDomain(
                hostname,
                domain.toLowerCase()
            )
        );

        if (!shouldBlock) {
            return;
        }

        await chrome.tabs.update(tabId, {
            url: chrome.runtime.getURL("blocked.html")
        });

    } catch (error) {

        console.debug(
            "Tab protection skipped:",
            error.message
        );
    }
}

// Check YouTube tabs already open

async function protectExistingTabs() {

    const tabs = await chrome.tabs.query({
        url: [
            "*://*.youtube.com/*",
            "*://*.youtu.be/*",
            "*://*.youtube-nocookie.com/*"
        ]
    });

    await Promise.allSettled(

        tabs
            .filter(tab => tab.id !== undefined)
            .map(tab => protectTab(tab.id))

    );
}

// Check newly loaded pages and URL changes

chrome.tabs.onUpdated.addListener(
    (tabId, changeInfo, tab) => {

        if (!tab.url) {
            return;
        }

        if (
            changeInfo.url ||
            changeInfo.status === "complete"
        ) {

            protectTab(tabId);

        }
    }
);

// Check when switching back to an existing tab

chrome.tabs.onActivated.addListener(
    activeInfo => {

        protectTab(activeInfo.tabId);

    }
);