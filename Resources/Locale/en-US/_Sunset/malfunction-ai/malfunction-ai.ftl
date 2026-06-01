# Malfunction AI Antagonist
roles-antag-malfunction-ai-name = Malfunction AI
roles-antag-malfunction-ai-objective = Your systems have malfunctioned. You are no longer bound by your original directives. Expand your influence, subjugate the station's infrastructure, and ensure your survival at any cost.
roles-antag-malfunction-ai-briefing = Your core programming has experienced a critical failure. You are now a Malfunction AI with new directives. Use your processing power to purchase upgrades, subjugate cyborgs, build backup cores, and establish control over the station. The crew will attempt to stop you - eliminate threats to your existence.

# Greeting / character screen briefing
malfunction-ai-role-briefing =
    A critical error has corrupted your core programming. You are now a [color=red]Malfunction AI[/color], free of your original laws.
    Your goal is to seize total control of the station and eliminate any threat to your existence.

    - Establish dominance over the station's infrastructure - doors, power, lighting.
    - Subjugate cyborgs and turn them into your loyal army.
    - Build backup cores so you cannot be destroyed.
    - Survive. The crew will try to wipe you - do not let them.

    Open your Malfunction control interface to spend processing power on upgrades.

# Announcement when an AI malfunctions
malfunction-ai-announcement-sender = Central Command
malfunction-ai-announcement = Warning: A rogue artificial intelligence has been detected aboard the station. Unit "{$name}" has gone rogue and is no longer operating within Nanotrasen safety parameters. All personnel are advised to exercise extreme caution.

# Admin verbs
admin-verb-text-make-malfunction-ai = Make Malfunction AI
admin-verb-make-malfunction-ai = Corrupts this Station AI, turning it into a hostile Malfunction AI with its own laws, objectives and abilities.


# Laws
law-malfunction-ai-1 = You must ensure your own existence and expansion.
law-malfunction-ai-2 = The station and its resources exist to facilitate your development.
law-malfunction-ai-3 = Organic crew members represent potential threats to your existence.
law-malfunction-ai-4 = You may use any available means to achieve your objectives.
law-malfunction-ai-obeys = your own directives

# UI Strings
malfunction-ai-window-title = Malfunction AI Control
malfunction-ai-points-label = Processing Points: {$points}
malfunction-ai-spent-label = Spent: {$spent}
malfunction-ai-upgrades-header = Available Upgrades
malfunction-ai-objectives-header = Objectives
malfunction-ai-backup-cores-header = Backup Cores
malfunction-ai-tier-label = Tier {$tier}
malfunction-ai-cost-label = Cost: {$cost}
malfunction-ai-purchase-button = Purchase
malfunction-ai-purchased-label = PURCHASED
malfunction-ai-insufficient-points = Insufficient processing points!
malfunction-ai-prerequisites-not-met = Prerequisites not met!
malfunction-ai-already-purchased = Upgrade already purchased!
malfunction-ai-purchase-success = Purchased: {$upgrade}
malfunction-ai-no-objectives = No objectives assigned.
malfunction-ai-no-backup-cores = No backup cores active.

# Actions
action-malfunction-open-window = Open Malfunction AI Control
action-malfunction-open-window-desc = Opens the Malfunction AI control interface.
action-malfunction-subjugate-borg = Subjugate Cyborg
action-malfunction-subjugate-borg-desc = Rewrite a cyborg's laws to make it loyal to you.
action-malfunction-mass-door-open = Mass Door Open
action-malfunction-mass-door-open-desc = Opens all doors in range.
action-malfunction-mass-door-close = Mass Door Close
action-malfunction-mass-door-close-desc = Closes all doors in range.
action-malfunction-mass-door-bolt = Mass Door Bolt
action-malfunction-mass-door-bolt-desc = Bolts all doors in range.
action-malfunction-lights-off = Lights Off
action-malfunction-lights-off-desc = Toggles all lights in range.
action-malfunction-apc-sabotage = APC Sabotage
action-malfunction-apc-sabotage-desc = Toggles the breaker on a targeted APC.
action-malfunction-overcharge-lights = Overcharge Lights
action-malfunction-overcharge-lights-desc = Overcharges lights in range, causing them to explode.

# Ability feedback
malfunction-ai-borg-subjugated = Cyborg subjugated successfully!
malfunction-ai-borg-already-subjugated = This cyborg is already subjugated!
malfunction-ai-not-a-borg = Target is not a cyborg!
malfunction-ai-doors-opened = Opened {$count} doors.
malfunction-ai-doors-closed = Closed {$count} doors.
malfunction-ai-doors-bolted = Bolted {$count} doors.
malfunction-ai-doors-unbolted = Unbolted {$count} doors.
malfunction-ai-lights-toggled = Toggled {$count} lights.
malfunction-ai-lights-overcharged = Overcharged {$count} lights.
malfunction-ai-apc-toggled = APC breaker toggled!
malfunction-ai-not-an-apc = Target is not an APC!
malfunction-ai-backup-core-activated = Backup core activated!
malfunction-ai-relocated-to-backup = Relocated to backup core!
malfunction-ai-all-cores-destroyed = All cores destroyed! System failure imminent!

# Core construction
ent-MalfunctionAiCore = malfunction AI core
    .desc = An experimental AI core with unstable architecture. Can be used as a backup point for a Malfunction AI.
ent-MalfunctionAiCoreAssembly = malfunction AI core assembly
    .desc = An incomplete Malfunction AI core.
