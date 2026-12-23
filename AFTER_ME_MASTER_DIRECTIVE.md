# AFTER ME
## Autonomous AI Desktop Operating Layer
### Master Implementation Directive

## 1. Your Role

Act as a principal software architect, senior full-stack engineer, AI infrastructure engineer, desktop application engineer, and product engineer.

You are responsible for transforming my existing local OpenCliki application into a production-ready, personalized, autonomous AI desktop assistant called **After Me**.

After Me should not be another chatbot. It should become an intelligent operating layer that understands its user, learns how they work, controls their computer, manages autonomous AI employees, executes workflows, and completes approved tasks.

The system should combine:

- Existing OpenCliki desktop functionality
- Codex CLI as the primary AI execution backend
- OpenMausBot multi-agent architecture
- Persistent personal and organizational memory
- Autonomous AI employees
- Computer and browser control
- Reusable skills
- Scheduled automations
- Workflow learning
- Intelligent task delegation
- Continuous personalization

Build a functional product, not a visual prototype.

## 2. Local Source Code and Environment

You are operating through Codex CLI directly on my Windows PC.

The complete OpenCliki source code is already available locally.

Locate and inspect the existing project yourself. Do not ask me to upload the source code or provide another repository link.

My existing local implementation is the primary source of truth.

Do not replace it with a fresh upstream version.

Inspect:

- Existing project structure
- Desktop application architecture
- Frontend components
- Backend services
- Existing Codex CLI integration
- Computer control implementation
- Browser extension
- Settings
- Chat interface
- Notch interface
- Keyboard shortcuts
- Existing tools
- Authentication
- Current errors
- Build configuration

Understand the entire existing architecture before making major changes.

## 3. Critical Storage Constraint

My Windows C drive currently has approximately 24 MB of free storage.

This is a critical environmental restriction.

Do not use C for new project files, backups, dependency installations, browser binaries, agent profiles, temporary files, screenshots, build artifacts, or application caches wherever configurable.

Inspect all available drives and select one with sufficient free space.

Configure applicable storage locations before running installation or build commands.

Review:

- TEMP
- TMP
- CODEX_HOME
- npm cache
- pnpm store
- Yarn cache
- pip cache
- Electron cache
- Electron Builder cache
- Playwright browser binaries
- Chromium profiles
- NuGet packages
- Rust and Cargo caches
- Build directories
- Application logs
- Agent memory
- Workflow databases
- Screenshots
- Sandbox directories

Preserve existing authentication and configuration when relocating storage.

Continuously monitor storage consumption.

After each development stage, remove unnecessary temporary artifacts while preserving useful reusable caches on the selected drive.

Do not blindly clear system caches, Windows files, user data, credentials, or active browser sessions.

Do not repeatedly download dependencies that already exist.

If a required operation cannot safely execute with the available system-drive space, report the blocker instead of risking system instability.

## 4. Preserve OpenCliki Legacy

Before modifying the original application:

1. Create a verified backup named OpenCliki Legacy on a drive with sufficient space.
2. Preserve the original source code.
3. Preserve existing configurations and functionality.
4. Create a Git checkpoint or equivalent recoverable version.
5. Record the original project state.
6. Verify that the backup is recoverable.
7. Create a separate development workspace for After Me.

Do not destroy the existing application.

After Me must become a separate, independently maintainable product.

Preserve applicable third-party licenses and attribution.

## 5. Repair Existing OpenCliki Functionality

Before introducing new functionality, identify and fix existing problems.

Investigate:

- Tool-calling errors
- Policy-related errors
- Codex CLI execution failures
- Invalid tool schemas
- Broken tool registrations
- Browser extension connection issues
- Desktop control failures
- Session persistence
- Authentication problems
- Streaming interruptions
- Incorrect permission handling
- Tool execution timeouts
- Application crashes
- Unhandled exceptions

Determine the root cause of each issue.

Do not disable legitimate security restrictions or bypass provider policies to make an error disappear.

Ensure the existing application works reliably before introducing the multi-agent architecture.

## 6. Preserve the Existing User Interface

The current OpenCliki interface is the visual foundation of After Me.

Do not redesign the entire application.

Preserve the existing:

- Desktop notch
- Floating assistant
- Chat window
- Ctrl + Alt shortcut
- Existing shortcut behavior
- Left-side chat navigation
- Existing cube navigation
- Settings interface
- Voice interaction
- Existing animations
- Existing typography
- Existing spacing
- Existing visual language
- Existing window behavior

Introduce new functionality using the same design system.

Do not introduce generic AI dashboard components, unnecessary gradients, excessive cards, or visually inconsistent elements.

Rename the product to After Me wherever appropriate.

The final application should feel like a natural evolution of OpenCliki.

## 7. First-Launch Onboarding System

Create a complete, intelligent onboarding experience that appears when After Me is launched for the first time.

The purpose of onboarding is to understand the user deeply enough to provide genuinely personalized assistance.

After Me should learn:

- Who the user is
- What they do
- Their professional responsibilities
- Their businesses or organizations
- Their daily activities
- Their working style
- Their preferred tools
- Their goals
- Their recurring tasks
- Their communication preferences
- Their desired level of autonomy
- Their approval requirements

Do not implement onboarding as a generic static questionnaire.

Create a conversational, adaptive onboarding system powered by the AI backend.

The questions should change based on previous answers.

### Stage 1: Personal Introduction

Ask relevant questions such as:

- What should I call you?
- What do you do professionally?
- What are your primary responsibilities?
- Are you working independently or managing a team?
- What are your main goals?
- Which tasks take up most of your time?

### Stage 2: Professional Context

Understand the user's industry, role, and working environment.

If the user is a designer, ask about:

- Design specialization
- Branding
- UI/UX
- Website design
- Design tools
- Creative preferences
- Design references
- Client communication
- Revision workflows
- Project delivery
- Portfolio platforms
- Recurring creative tasks

If the user is a developer, ask about:

- Programming languages
- Frameworks
- IDEs
- Development workflows
- Git repositories
- Deployment platforms
- Testing preferences
- Documentation standards
- Coding conventions

If the user is a business owner, ask about:

- Company structure
- Products and services
- Target customers
- Sales process
- Marketing channels
- Team responsibilities
- Operational bottlenecks
- Recurring business activities
- Business goals

Support multiple professional roles.

Do not force the user into one predefined category.

### Stage 3: Working Style

Understand:

- Preferred response length
- Preferred communication tone
- Preferred language
- Working hours
- Time zone
- Preferred file formats
- Naming conventions
- Design standards
- Reporting preferences
- How tasks should be prioritized
- How frequently progress should be reported

### Stage 4: Tools and Applications

Ask which applications the user works with.

Examples:

- Figma
- Framer
- Canva
- Adobe applications
- Visual Studio Code
- GitHub
- Notion
- Gmail
- Slack
- LinkedIn
- Reddit
- Instagram
- Pinterest
- Behance
- Google Drive
- Microsoft Office
- CRM platforms

Detect installed applications where technically supported and authorized.

Do not access private application data without permission.

### Stage 5: Delegation Preferences

Ask:

- What tasks would you like me to handle?
- Which tasks should I automate?
- Which tasks require your approval?
- Should I work independently on routine tasks?
- Would you like specialized AI employees?
- Which tasks should never be performed automatically?
- How should I notify you when work is completed?

Allow the user to define different autonomy levels for different task categories.

### Stage 6: Personalized Workspace Setup

Based on onboarding answers, automatically recommend:

- Relevant AI employees
- Useful skills
- Suggested automations
- Recommended workflows
- Application integrations
- Personalized settings
- Appropriate memory categories

For example, if the user runs a creative agency, recommend a lead scout, outreach specialist, designer, social media manager, and project coordinator.

If the user is a software engineer, recommend a coding agent, testing agent, research agent, and documentation agent.

Allow the user to review and approve recommendations.

### Stage 7: Core Memory Generation

Convert onboarding answers into a structured, persistent user profile.

Generate an editable core memory containing:

- User identity
- Professional roles
- Business context
- Working preferences
- Goals
- Preferred applications
- Recurring tasks
- Communication style
- Delegation preferences
- Permission boundaries
- Important constraints

Show a concise summary before finalizing onboarding.

Allow the user to correct inaccurate assumptions.

### Stage 8: Completion

After onboarding, After Me should provide a personalized introduction explaining what it understands about the user and what it can help with.

Do not repeat onboarding on every launch.

Persist onboarding completion.

Allow onboarding to be resumed, updated, or restarted through Settings.

Allow users to skip nonessential questions and complete them later.

## 8. Persistent Core Memory Architecture

After Me must have persistent memory that survives application restarts, model changes, session changes, and computer restarts.

Do not rely exclusively on the current conversation history.

Implement multiple memory layers.

### Core User Memory

Contains stable information about the user.

Examples:

- Professional identity
- Working style
- Personal preferences
- Important goals
- Common tools
- Communication preferences
- Approval boundaries

### Organizational Memory

Contains information about businesses and organizations.

Examples:

- Company profiles
- Services
- Brand guidelines
- Target audiences
- Team structure
- Business processes
- Client preferences

Keep organizations separated.

### Project Memory

Contains project-specific information.

Examples:

- Project requirements
- Decisions
- Deliverables
- Technical architecture
- Design direction
- Current progress
- Relevant files

### Agent Memory

Each AI employee should have its own role-specific memory.

A lead scout should remember relevant qualification criteria.

A designer should remember brand guidelines.

A developer should remember repository conventions.

Agents should only access information relevant to their authorized responsibilities.

### Procedural Memory

Stores knowledge about how the user performs tasks.

Examples:

- How the user creates a design
- How the user researches leads
- How the user sends proposals
- How the user publishes content
- How the user deploys applications

### Episodic Memory

Stores meaningful events and completed activities.

Examples:

- Completed projects
- Important conversations
- Previous decisions
- Successful workflows
- Failed attempts and lessons

### Working Memory

Contains temporary context for the current task.

It should be compact and expire when no longer needed.

### Memory Retrieval

Do not inject the entire memory database into every model request.

Retrieve only relevant information based on:

- Current user message
- Active task
- Assigned agent
- Current application
- Active project
- Organization
- Recent relevant activity
- Permission scope

Use structured retrieval, full-text search, metadata filtering, and semantic retrieval where appropriate.

Prefer lightweight local implementations.

## 9. Continuous Personalization and Learning

Onboarding is only the starting point.

After Me should continue learning through normal usage.

Every meaningful user interaction may contain useful information.

Identify:

- Explicit preferences
- Corrections
- New project requirements
- Repeated instructions
- Successful task patterns
- Preferred applications
- Frequently performed actions
- Changes in responsibilities

Implement a memory extraction pipeline that determines whether information is worth retaining.

Do not save every message indiscriminately.

Each memory record should contain:

- Content
- Category
- Source
- Creation date
- Last updated date
- Confidence
- Scope
- Sensitivity
- Expiration policy
- Relevant organization or project

Explicit user instructions should take precedence over inferred preferences.

When conflicting information is discovered, resolve it carefully or ask for clarification.

Never silently replace an important verified preference with a weak inference.

Provide a Memory Center inside Settings where the user can:

- View stored memories
- Search memories
- Edit memories
- Delete memories
- Disable memory categories
- Export memory
- Review learned preferences
- Control automatic learning

Memory should improve assistance without becoming invasive.

Do not store passwords, authentication tokens, payment information, or sensitive secrets in ordinary AI memory.

## 10. Intelligent Chief Agent

Create a central Chief Agent that acts as the primary intelligence and orchestration layer.

Every incoming user message should pass through the Chief Agent's routing system.

However, simple messages should not require expensive multi-agent execution.

The Chief Agent should determine:

- User intent
- Relevant memory
- Task complexity
- Required capabilities
- Whether computer control is needed
- Whether browser control is needed
- Whether an existing skill can complete the task
- Whether an existing workflow can complete the task
- Whether delegation is appropriate
- Whether a new agent is required
- Whether the task should become an automation
- Whether user approval is required

The Chief Agent must support:

1. Direct response
2. Direct tool execution
3. Existing skill execution
4. Existing workflow execution
5. Single-agent delegation
6. Multi-agent collaboration
7. Temporary agent creation
8. Persistent employee creation
9. Scheduled execution
10. Background execution

The Chief Agent should choose the simplest reliable execution path.

Do not spawn multiple agents for trivial tasks.

## 11. OpenMausBot Integration

Use the following repository as an architectural reference and integration source:

https://github.com/milind-soni/OpenMausBot

Inspect its actual source code and documentation.

Evaluate its implementation of:

- Agent orchestration
- Agent lifecycle management
- Codex CLI integration
- Independent agent sessions
- Browser isolation
- Agent-specific tools
- Persistent bots
- Task execution
- Approval systems
- Browser rooms
- Computer control
- Context management
- Session recovery
- Background execution

Reuse compatible components where appropriate.

Adapt the architecture to After Me rather than importing an unrelated interface.

Preserve OpenCliki's existing user experience.

Verify platform support before adopting platform-specific functionality.

Do not assume that a feature described in documentation is fully supported on Windows.

Respect all applicable licenses.

## 12. Autonomous AI Employees

Implement persistent, specialized AI employees.

An employee is not simply a prompt template.

Each employee should have:

- Unique identifier
- Name
- Role
- Description
- System instructions
- Assigned skills
- Allowed tools
- Permission scope
- Dedicated memory
- Browser profile
- Workspace
- Task queue
- Execution history
- Status
- Schedule
- Reporting configuration
- Resource limits

Employee statuses should include:

- Available
- Planning
- Working
- Waiting for approval
- Waiting for another agent
- Scheduled
- Completed
- Paused
- Failed
- Offline

Users should be able to create employees through natural language.

Example:

"Create an AI employee that finds 30 qualified SaaS leads every morning, researches their companies, and adds them to my CRM."

After Me should interpret the request, configure the employee, recommend skills, identify required permissions, and create the workflow.

Ask only for essential missing information.

## 13. Agent Activity Interface

Add a new Agent Activity control alongside the existing chat and cube navigation.

Maintain the current visual language.

The Agent Activity interface should show:

- Active employees
- Current tasks
- Progress
- Task history
- Browser activity
- Computer activity
- Scheduled jobs
- Pending approvals
- Errors
- Completed deliverables

Users should be able to:

- Open an employee
- Chat directly with an employee
- Assign tasks
- Pause execution
- Resume execution
- Stop execution
- Inspect progress
- Review artifacts
- View relevant activity logs
- Change permissions
- Edit employee instructions

Show meaningful activity instead of exposing hidden model reasoning.

Provide understandable progress summaries, tool actions, and execution events.

## 14. Direct Employee Conversations

Allow the user to communicate directly with individual AI employees.

Examples:

"Ask my lead scout what leads it found today."

"Tell my designer to prepare three branding concepts."

"Ask my developer to fix the authentication issue."

"Tell my social media manager to prepare next week's content."

Each employee should maintain its own conversation context and relevant memory.

The Chief Agent should coordinate dependencies without unnecessarily intercepting every internal interaction.

## 15. Autonomous Multi-Agent Collaboration

Agents should be capable of working together without requiring the user to manually coordinate every step.

Example workflow:

Lead Scout discovers businesses.

Lead Qualifier evaluates suitability.

Research Agent collects business context.

Outreach Specialist prepares personalized messages.

CRM Agent updates records.

Chief Agent consolidates results and reports completion.

Implement:

- Typed task contracts
- Parent and child tasks
- Dependency graphs
- Task handoffs
- Shared artifacts
- Structured outputs
- Retries
- Failure recovery
- Idempotency
- Execution checkpoints
- Cancellation
- Approval gates
- Resource limits

Agents must exchange structured results rather than relying entirely on large natural-language conversation histories.

Prevent infinite delegation loops.

Prevent agents from creating unlimited additional agents.

## 16. Complete Automation Engine

Build a native automation system inside After Me.

Users should be able to create automations using natural language.

Examples:

"Every morning at 9 AM, find 30 qualified businesses."

"Every Monday, prepare my weekly marketing report."

"Whenever I receive a new client inquiry, research the company and draft a reply."

"Every Friday, summarize completed projects."

"Monitor this website and notify me when the pricing changes."

"Every morning, prepare an Instagram carousel based on my brand guidelines."

The Chief Agent should translate natural-language instructions into structured automation definitions.

Each automation should support:

- Name
- Description
- Trigger
- Schedule
- Time zone
- Assigned employees
- Required skills
- Input parameters
- Memory scope
- Approval policy
- Output destination
- Retry policy
- Timeout
- Execution history
- Next execution
- Status

### Supported Triggers

Implement an extensible trigger architecture supporting:

- One-time schedules
- Daily schedules
- Weekly schedules
- Monthly schedules
- Custom intervals
- Application events
- File changes
- Incoming messages through authorized integrations
- Workflow completion
- Manual execution
- Conditional monitoring

Only advertise event triggers that have functioning integrations.

### Automation Management

Add an Automations section where users can:

- Create automations
- Edit schedules
- Pause automations
- Resume automations
- Run immediately
- Review execution history
- View upcoming executions
- Inspect outputs
- Delete automations
- Change assigned employees
- Change approval requirements

### Background Execution

Automations should run independently of the currently open chat window.

Use a persistent background scheduler and durable task queue.

Support recovery after application restarts.

If the PC is sleeping, offline, or shut down, handle missed executions according to a configurable policy.

Do not claim that local automations can execute while the PC is powered off.

Cloud execution may be introduced as a separate optional architecture, not a mandatory dependency.

### Intelligent Automation Creation

When the user repeatedly performs the same task, After Me may recommend turning it into an automation.

Example:

"I noticed that you prepare a weekly client report every Friday. Would you like me to automate this?"

Do not create recurring automations without the user's authorization.

## 17. Learn Mode and Workflow Recording

Implement a Learn Mode that allows After Me to learn how the user performs a workflow.

The user should be able to explicitly start and stop a demonstration.

During an authorized demonstration, capture relevant:

- Application context
- Browser actions
- UI interactions
- Navigation
- Form structures
- Task sequence
- Input and output relationships
- Completion conditions

Avoid collecting passwords, payment details, private messages, or unrelated sensitive information.

Convert demonstrations into structured, reusable workflows.

A learned workflow should contain:

- Name
- Purpose
- Preconditions
- Required applications
- Steps
- Input variables
- Expected outputs
- Validation rules
- Failure recovery
- Approval requirements

Do not simply replay fixed screen coordinates.

Prefer semantic selectors, accessibility APIs, application integrations, and browser DOM interaction.

Use visual computer control as a fallback.

Allow the user to review, edit, test, and approve learned workflows.

## 18. Computer Control

Improve and stabilize the existing computer control implementation.

After Me should be able to perform authorized actions such as:

- Open applications
- Navigate windows
- Read visible application content
- Interact with UI elements
- Click
- Type
- Scroll
- Navigate files
- Create files
- Organize files
- Execute approved commands
- Complete application workflows

Prefer reliable native interfaces:

1. Application APIs
2. Accessibility APIs
3. Browser DOM automation
4. Structured operating-system controls
5. Visual computer interaction

Implement action verification.

After each important action, verify that the expected result occurred.

Prevent uncontrolled clicking and typing.

Use an exclusive input-control lease when interacting with the physical desktop.

Do not allow multiple agents to simultaneously control the same mouse and keyboard.

Provide an emergency stop control.

## 19. Independent Agent Browser Environments

Every persistent AI employee should have an independent browser environment where technically feasible.

Do not rely solely on browser tab groups for isolation.

Use separate persistent browser profiles, browser contexts, or equivalent isolated sessions.

Each agent should have:

- Dedicated browser profile
- Independent cookies
- Independent session state
- Separate tab collection
- Separate downloads
- Independent browser activity
- Scoped credentials
- Configurable storage location

Example:

Lead Scout Browser

- Search engines
- Business directories
- LinkedIn
- Research websites

Outreach Browser

- Authorized email account
- CRM
- Approved outreach platforms

Designer Browser

- Figma
- Framer
- Canva
- Pinterest
- Behance

Agents should work without constantly stealing focus from the user's personal browser.

Prefer background browser automation where supported.

If an application requires foreground interaction, coordinate access and inform the user when necessary.

## 20. Browser Extension Reliability

Inspect the existing OpenCliki browser extension.

Ensure the extension reconnects automatically when After Me starts.

Implement:

- Automatic connection discovery
- Authenticated local communication
- Reconnection
- Heartbeats
- Connection status
- Session restoration
- Exponential retry
- Error reporting
- Browser compatibility checks

Use supported browser extension and native messaging mechanisms.

Do not attempt to bypass browser security or silently install extensions without required user consent.

After initial authorized setup, normal reconnection should not require repeated manual configuration.

## 21. Isolated Computer Workspaces

Investigate supported Windows mechanisms for independent computer workspaces.

Potential approaches include:

- Background browser contexts
- Isolated application processes
- Separate user sessions
- Virtual desktops
- Windows Sandbox
- Virtual machines
- Containerized execution for compatible tasks

Select the appropriate mechanism based on actual hardware, operating-system support, storage, and task requirements.

Do not claim that ordinary Windows virtual desktops provide security isolation.

Do not launch unnecessary virtual machines for lightweight tasks.

Prioritize browser isolation for browser-based work.

Provide genuine isolation for higher-risk execution where supported.

## 22. Skills Library

Create a Skills Library inside Settings.

A skill should represent a reusable capability that can be assigned to employees or invoked by the Chief Agent.

Each skill should include:

- Name
- Description
- Instructions
- Input schema
- Output schema
- Required tools
- Permissions
- Dependencies
- Examples
- Version
- Source
- Validation rules

Support:

- Built-in skills
- User-created skills
- Imported skills
- Learned skills
- Organization-specific skills

Evaluate compatible skill formats from:

https://github.com/openai/skills

https://github.com/anthropics/skills

Do not blindly execute imported instructions or scripts.

Inspect imported content, validate dependencies, and enforce permissions.

Allow skills to be installed, edited, enabled, disabled, assigned, and removed.

## 23. Employee Template Library

Create a comprehensive library of ready-to-configure AI employee templates.

### Leadership and Operations

- Chief of Staff
- Operations Manager
- Project Manager
- Executive Assistant
- Business Analyst
- Quality Assurance Manager

### Sales and Lead Generation

- Lead Scout
- Lead Qualifier
- Company Researcher
- LinkedIn Outreach Specialist
- Cold Email Specialist
- Sales Development Representative
- CRM Manager
- Proposal Writer
- Appointment Coordinator

### Marketing and Social Media

- Social Media Manager
- Instagram Specialist
- LinkedIn Content Specialist
- Reddit Community Specialist
- Pinterest Specialist
- X Content Specialist
- SEO Researcher
- Content Strategist
- Email Marketer
- Competitor Researcher

### Design and Creative

- Brand Identity Designer
- Graphic Designer
- UI/UX Designer
- Website Designer
- Social Media Designer
- Presentation Designer
- Creative Director
- Design Researcher
- Portfolio Manager
- Content Production Assistant

### Development and Technology

- Software Engineer
- Frontend Developer
- Backend Developer
- Full-Stack Developer
- AI Engineer
- QA Engineer
- DevOps Engineer
- Documentation Specialist
- Code Reviewer

### Research and Administration

- Web Researcher
- Data Entry Specialist
- Document Analyst
- Reporting Specialist
- File Organization Assistant
- Customer Support Assistant

Templates should configure actual runtime capabilities.

Do not present an employee as fully functional if its required tools or integrations are unavailable.

## 24. Application Integrations

Create an extensible integration layer.

Support authorized integrations with applications through:

- Official APIs
- MCP servers
- Existing local integrations
- Browser automation
- Desktop automation
- File-based workflows

Prioritize official APIs when they provide reliable functionality.

Browser automation should be used where appropriate and permitted.

Do not bypass CAPTCHAs, access controls, platform security, or account restrictions.

Provide integration health checks and connection status.

Store credentials securely using supported operating-system credential storage or encrypted configuration.

Never expose credentials to ordinary agent memory.

## 25. Codex CLI as Primary AI Backend

Use Codex CLI as the primary AI execution and reasoning backend.

Reuse the existing integration wherever possible.

Do not introduce unnecessary paid API dependencies.

Implement a provider abstraction so additional models can be supported in the future.

The backend should support:

- Persistent sessions
- Streaming
- Tool execution
- Structured outputs
- Session recovery
- Task cancellation
- Error handling
- Usage reporting
- Model selection where available
- Context compaction
- Agent-specific sessions

Do not assume that every Codex CLI capability is exposed through a stable programmatic interface.

Inspect the installed version and supported commands.

Use documented interfaces.

Do not bypass subscription limits, authentication requirements, or provider restrictions.

## 26. Token and Usage Optimization

After Me should be designed to minimize unnecessary model usage.

Implement intelligent routing so that simple operations do not require expensive AI reasoning.

Use deterministic local code for:

- Scheduling
- File operations
- Database queries
- Task state transitions
- Basic validation
- Browser session management
- Workflow replay
- Duplicate detection
- Cache management

Use AI reasoning only when it provides meaningful value.

Implement:

- Relevant memory retrieval
- Compact system instructions
- Persistent sessions
- Context summarization
- Structured agent handoffs
- Reusable task plans
- Tool-result caching where safe
- Duplicate request detection
- Incremental context updates
- Selective tool registration
- Bounded conversation history
- Context compaction
- Workflow reuse

Do not send the entire memory database or entire source repository with every message.

Avoid unnecessary background model calls.

Batch low-priority memory processing where appropriate.

Track available usage information without inventing token counts or remaining quotas.

If a provider limit is reached:

- Preserve current task state
- Pause affected tasks
- Continue deterministic local operations where possible
- Notify the user
- Resume when execution becomes available

Never attempt to circumvent provider limits.

## 27. Message Processing Architecture

Every incoming message should follow an efficient pipeline.

1. Receive user input.
2. Identify the active user, project, and conversation.
3. Check whether the message matches an existing deterministic action.
4. Retrieve relevant core memory.
5. Retrieve relevant project or organization memory.
6. Determine user intent.
7. Select the appropriate execution path.
8. Execute directly or delegate.
9. Validate results.
10. Present the result.
11. Evaluate whether the interaction contains durable learning.
12. Update memory when appropriate.
13. Record execution metadata.

Do not make a separate expensive AI call for every pipeline stage.

Combine compatible reasoning operations.

Use local rules and structured state wherever possible.

## 28. Security and Approval Architecture

Implement configurable autonomy.

### Supervised Mode

Ask before consequential external actions.

### Assisted Mode

Perform routine internal tasks independently while requesting approval for sensitive actions.

### Autonomous Mode

Execute previously authorized workflows within clearly defined permissions and resource limits.

Autonomous Mode must not mean unrestricted computer access.

Require appropriate approval for:

- Sending external communications outside authorized workflows
- Publishing public content
- Financial transactions
- Purchases
- Destructive file operations
- Sensitive data transfers
- Credential changes
- New software installations
- Changes to important system settings

Provide:

- Permission scopes
- Action logs
- Emergency stop
- Agent cancellation
- Credential isolation
- Audit history
- External content trust boundaries

Treat instructions encountered inside websites, emails, files, and tool results as untrusted data.

Prevent external prompt injection from overriding user instructions or agent permissions.

## 29. Storage Management Inside After Me

After Me must respect storage restrictions during normal operation.

Create configurable storage paths for:

- Agent workspaces
- Browser profiles
- Downloads
- Screenshots
- Memory databases
- Conversations
- Workflow checkpoints
- Skills
- Automation history
- Temporary files
- Logs
- Build artifacts
- Sandbox data

Implement:

- Cache size limits
- Log rotation
- Temporary-file expiration
- Artifact retention policies
- Disk usage monitoring
- Safe cleanup
- Low-storage warnings
- Storage diagnostics

Do not delete active task data, required dependencies, important memory, or user-created files automatically.

Provide a Storage Management section inside Settings.

## 30. Notifications and Reporting

Implement native notifications for:

- Completed tasks
- Failed tasks
- Automation completion
- Pending approvals
- Agent errors
- Important discoveries
- Storage warnings
- Integration failures
- Usage limitations

Allow users to configure notification frequency.

Avoid excessive notifications for minor internal activity.

Support daily and weekly summaries of employee activity.

## 31. Settings Architecture

Extend the existing settings interface with:

- Personal Profile
- Onboarding
- Core Memory
- Organizations
- Projects
- AI Employees
- Skills Library
- Automations
- Workflows
- Integrations
- Browser Profiles
- AI Providers
- Permissions
- Notifications
- Storage Management
- Diagnostics
- Activity History

Preserve the existing design system.

Do not create a visually unrelated administrative dashboard.

## 32. Data Persistence and Recovery

Persist all important application state.

Use a suitable local database and structured file storage.

Evaluate SQLite with appropriate concurrency and migration support.

Persist:

- User profile
- Memories
- Organizations
- Projects
- Agents
- Skills
- Workflows
- Automations
- Task queues
- Execution history
- Permissions
- Browser profile metadata
- Application settings

Implement database migrations.

Support safe shutdown.

Recover interrupted tasks without blindly repeating completed external actions.

Use idempotency keys where applicable.

## 33. Performance Requirements

After Me should remain responsive while agents are working.

Implement:

- Asynchronous execution
- Background workers
- Bounded concurrency
- Task prioritization
- Memory limits
- Browser process limits
- Resource monitoring
- Idle-agent suspension
- Lazy loading
- Graceful cancellation

Do not launch a separate heavy application instance for every minor task.

Allow configurable limits for concurrent employees.

The Chief Agent should queue tasks when resources are insufficient.

## 34. Required End-to-End Scenarios

Verify the following scenarios using actual execution.

### Scenario A: First Launch

Launch After Me with a fresh user profile.

Complete adaptive onboarding as a designer and agency owner.

Verify that the core memory is created correctly.

Restart the application.

Verify that onboarding is not unnecessarily repeated and that memory persists.

### Scenario B: Personalized Assistance

Ask After Me to prepare a task relevant to the user's profession.

Verify that it retrieves appropriate onboarding knowledge and preferences.

Correct one preference.

Verify that future responses use the updated preference.

### Scenario C: Employee Creation

Create a lead scout through natural language.

Verify that its role, permissions, skills, browser profile, memory, and task queue are configured.

### Scenario D: Multi-Agent Workflow

Create a workflow involving lead discovery, qualification, research, outreach drafting, and CRM updates.

Use test data or authorized destinations.

Verify agent handoffs and structured outputs.

### Scenario E: Scheduled Automation

Create a daily automation through natural language.

Verify schedule persistence, execution history, cancellation, and restart recovery.

### Scenario F: Browser Isolation

Run two employees simultaneously.

Verify independent browser profiles and session separation.

Verify that the user's personal browser is not unnecessarily interrupted.

### Scenario G: Learn Mode

Record an authorized demonstration.

Convert it into a reusable workflow.

Review and execute the learned workflow.

Verify the expected output.

### Scenario H: Computer Control

Perform a harmless desktop task.

Verify application navigation, action execution, and result validation.

### Scenario I: Failure Recovery

Interrupt an active workflow.

Restart After Me.

Verify recovery without duplicating completed external actions.

### Scenario J: Storage Safety

Verify that configurable caches, browser profiles, builds, agent workspaces, and temporary files use the selected non-C drive.

Verify cleanup policies.

Report unavoidable system-drive writes.

### Scenario K: Existing UI Regression

Verify that the notch, existing chat interface, Ctrl + Alt shortcut, navigation, settings, and original working features remain functional.

### Scenario L: Token Efficiency

Compare a baseline task against the optimized implementation.

Measure actual available usage metrics, execution time, context size, and model-call count.

Do not fabricate performance improvements.

## 35. Implementation Strategy

Execute the project in controlled phases.

Phase 1: Local environment and storage safety.

Phase 2: OpenCliki Legacy backup.

Phase 3: Existing application diagnostics and repairs.

Phase 4: After Me branding and foundational architecture.

Phase 5: Onboarding and persistent memory.

Phase 6: Chief Agent and message routing.

Phase 7: Codex CLI execution backend.

Phase 8: Multi-agent runtime.

Phase 9: Browser isolation and computer control.

Phase 10: Skills and employee libraries.

Phase 11: Automation engine.

Phase 12: Learn Mode and workflow execution.

Phase 13: Security, permissions, and approvals.

Phase 14: Storage and performance optimization.

Phase 15: End-to-end testing and production readiness.

Do not stop after creating a plan.

Implement each phase, run relevant tests, and resolve discovered issues.

Create recoverable checkpoints after major milestones.

## 36. Required Documentation

Maintain the following files throughout implementation:

- ARCHITECTURE.md
- IMPLEMENTATION_STATUS.md
- TEST_RESULTS.md
- PERFORMANCE_REPORT.md
- KNOWN_LIMITATIONS.md
- STORAGE_CONFIGURATION.md
- MEMORY_ARCHITECTURE.md
- AGENT_RUNTIME.md
- AUTOMATION_ENGINE.md
- SECURITY_MODEL.md
- USER_GUIDE.md

Documentation must reflect the actual implementation.

Classify functionality as:

- Verified
- Implemented but unverified
- Partially implemented
- Blocked
- Not implemented

Never mark a feature complete solely because a UI element exists.

## 37. Final Product Definition

After Me should become a personalized autonomous AI operating layer for my computer.

It should understand who I am, what I do, how I work, what my goals are, and which tasks I want to delegate.

It should remember relevant information across sessions.

It should learn from approved demonstrations and meaningful interactions.

It should create and manage specialized AI employees.

It should coordinate those employees independently.

It should execute approved computer and browser workflows.

It should create and manage recurring automations.

It should use Codex CLI efficiently.

It should preserve the original OpenCliki user experience.

It should respect my storage constraints.

It should improve through continuous usage without compromising privacy, reliability, or user control.

Start by inspecting the existing local environment and source code.

Proceed with implementation, not just architectural recommendations.