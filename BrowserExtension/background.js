const RULE_ID = 1;

async function enableBlocking() {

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
                    requestDomains: [
                        "youtube.com",
                        "youtu.be",
                        "instagram.com",
                        "x.com",
                        "discord.com"
                    ],

                    resourceTypes: [
                        "main_frame",
                        "sub_frame"
                    ]
                }
            }
        ]
    });

    await chrome.action.setBadgeText({
        text: "ON"
    });
    await protectExistingTabs();

    await chrome.action.setBadgeBackgroundColor({
        color: "#25855A"
    });

    console.log("ColdBlocker activated.");
}

async function disableBlocking() {

    await chrome.declarativeNetRequest.updateSessionRules({
        removeRuleIds: [RULE_ID]
    });

    await chrome.action.setBadgeText({
        text: ""
    });

    console.log("ColdBlocker deactivated.");
}

chrome.action.onClicked.addListener(async () => {

    const rules =
        await chrome.declarativeNetRequest.getSessionRules();

    const isActive =
        rules.some(rule => rule.id === RULE_ID);

    if (isActive) {

        await chrome.alarms.clear("unlock");

        await disableBlocking();

    } else {

        await chrome.alarms.create("unlock", {
            delayInMinutes: 1
        });

        await enableBlocking();
    }
});

chrome.alarms.onAlarm.addListener(async (alarm) => {

    if (alarm.name === "unlock") {
        await disableBlocking();
    }
});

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