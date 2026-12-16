# The plan of a check: can the plugins orchestrate complex tasks

Status: an architectural plan of checking the product.

This document answers one product question:

**Can a person open Visual Studio or VS Code in a real project,
give a complex task from `orchestrator prompts.txt` and receive from XIIGen
the right logistics of solving this task?**

Here "orchestration" does not mean simply a JSON, a flow diagram or a list of actions.

The orchestration of a task is the ability of the system to rise to the level of a person
who leads complex work:

- to understand which goal the person really wants to reach;
- to understand which parts of the project take part in this goal;
- to lay the way to the goal out into large stages;
- inside every large stage to lay the work out into small clear steps;
- to determine what has to be learned first from the code, documentation, wiki or RAG;
- to understand where Angular, .NET, SQL, design, deployment, skills and AI models
  are parts of one system;
- to say what can be done at once and where one must not go further without evidence;
- to give the person such a route by which the project can really be led.

The plugin must not "be the brain" itself. The plugin must be an entrance into XIIGen:
it accepts a task from a real development environment, passes the project context,
and then shows the user a humanly understandable orchestration of the solution.

## 1. What we check

We check two plugins:

- Visual Studio plugin;
- VS Code plugin.

For each plugin it has to be proven not that it launches but that through
it the user receives the right top-level logistics of the work.

A success looks like this:

```text
The user gave a complex task.
The plugin passed the task and the project into XIIGen.
XIIGen understood the goal.
XIIGen understood the project context.
XIIGen proposed large stages of the solution.
XIIGen laid every stage out into concrete steps.
XIIGen showed which parts of the code, design, documentation, wiki and RAG have to be read.
XIIGen said what can be done, what must not be done without evidence, and which result is expected.
```

If the system instead returns a general text, generic advice or a beautiful
technical report, the product task is not solved.

## 2. What is not considered orchestration

This is not orchestration:

- "the project has to be analyzed";
- "a plan has to be created";
- "RAG has to be used";
- "Angular and .NET have to be checked";
- "tests have to be written";
- "implementation phases have to be made";
- `passed=true`;
- "864 rows passed";
- "the plugin returned a non-empty JSON";
- "the answer contains the word flow";
- "the answer contains a list of units";
- "the answer could have been written without opening the project".

All this can be a part of the result but by itself does not prove that the system
can orchestrate a complex task.

## 3. The human form of a right answer

The right answer of the plugin must read approximately like this:

```text
I understood the goal: you want ...

This is not a single edit. This is a complex task.

First it has to be understood:
- which parts of the current project belong to this goal;
- which linked projects take part;
- where the client logic is;
- where the server logic is;
- where the storage or stored procedures are;
- which documents or wiki answers are needed before the solution.

Large stage 1: ...
Why it is needed: ...
Small steps:
- ...
- ...
The expected result of the stage: ...

Large stage 2: ...
Why it is needed: ...
Small steps:
- ...
- ...
The expected result of the stage: ...

Where guessing is not allowed:
- ...

What can be done next:
- ...
```

Such an answer shows the person a route of the solution. Not simply "to do something"
but how to lead complex work from the intention to the result.

## 4. The main check on real code

The check must go not in the abstract but on real projects:

```text
C:\Projects\bizguide-client
C:\Projects\GenieDynamicApp
C:\Projects\GenieDynamicServer
C:\Projects\geniesoftGameMVP
C:\Projects\geniesoftGameMVPServer
C:\Projects\wizGameserver
C:\Projects\genietasks
C:\Projects\askapediaweb
C:\Projects\xiigen-flows-dot-net-angular
C:\Projects\xiigen-platform-dot-net-angular
```

Why this matters:

- on an Angular-only project the system must understand that it sees only the client;
- on Angular + .NET projects the system must link the client and the server as one
  business system;
- if there are SQL stored procedures, they must enter the business logic;
- if there is no SQL evidence, the system has no right to pretend that it knows the SQL path;
- on translated XIIGen projects the system must understand exactly the flow/platform
  meaning and not give a generic enterprise plan.

## 5. Three main examples of orchestration from the prompt file

These three examples are the core of the check. They show what it means to
"orchestrate a task" at the human level.

### 5.1. The user wants to create a system from Figma

What the person wants:

They bring Figma and choose a client technology, a server technology and a database.
But in our check this is not an abstract new project. Most often there is already
ready code next to it. Therefore the right question is not "how to generate a system from Figma"
but:

```text
How to relate a new design to an already existing system and understand what can be
reused, what can be re-dressed skin/theme, what has to be redone, and whether an
upgrade of the stack is needed before the implementation?
```

The right orchestration:

Large stage 1: understand the existing product before analyzing Figma.

Small steps:

- find the current screens/routes/pages;
- find the current components/shared components;
- find the current navigation structure;
- find the current theme/skin/design tokens/styles;
- find the state management;
- find the API calls from the screens;
- find the backend endpoints/services if there is a linked server;
- find SQL/stored procedures if they take part in the flow;
- understand which business flows are already implemented.

The expected result:

- a map of the existing screens;
- a map of the existing components;
- a map of the link UI -> API -> server -> data;
- a list of places where the design can be changed safely;
- a list of places where a change of the design can touch business logic.

Failure:

- the plugin analyzes Figma at once and does not look at the current code;
- the plugin does not know which screens already exist;
- the plugin does not understand that a part of the design can already be implemented.

Large stage 2: understand Figma as a new product intent.

Small steps:

- go over the Figma screens;
- understand the purpose of every screen;
- find repeating components;
- find user journeys;
- find new states;
- find new forms/actions;
- understand which actions require backend logic;
- understand which screens are new and which resemble existing ones.

The expected result:

- a map of Figma screens;
- a map of Figma components;
- a map of user journeys;
- a list of new requirements that the current system does not have.

Failure:

- Figma is turned only into HTML/CSS;
- the user journey is not singled out;
- the backend/data needs are not noticed.

Large stage 3: match Figma with the existing screens.

Small steps:

- for every Figma screen find the closest existing screen;
- determine: this is a new screen, a redesign of an existing screen or a variation;
- for every Figma component find the closest existing component;
- determine whether the existing component can be reused;
- determine whether a new component is needed;
- determine which routes/navigation have to be changed;
- determine which API contracts already suit;
- determine which API contracts have to be extended;
- determine which server/data changes are needed.

The expected result:

```text
Figma screen A -> existing screen X -> redesign only / new behavior / new module
Figma component B -> existing component Y -> reuse / extend / replace
Figma action C -> existing API Z -> reuse / extend / missing backend evidence
```

Failure:

- there is no screen-to-screen mapping;
- there is no component-to-component mapping;
- the plugin does not distinguish a redesign from new functionality.

Large stage 4: evaluate whether skin/theme can be changed without a full redo.

Small steps:

- check whether there is a centralized theme;
- check whether there are design tokens;
- check whether there is a shared component library;
- check that colours/layout/styles are not hardcoded in the screens;
- check whether Figma can be applied through theme-level changes;
- determine where component-level changes are needed;
- determine where a screen rewrite is needed;
- determine the price of every variant.

The expected result:

```text
Skin/theme change possible: yes / partially / no.

If yes:
- which theme files to change;
- which shared components to update;
- which screens will automatically receive the new style.

If partially:
- what is covered by the theme;
- which components have to be rewritten;
- which screens require manual work.

If no:
- why the current UI architecture does not allow a skin replacement;
- which refactor is needed before the design is applied.
```

Failure:

- the plugin does not check whether the skin can be changed;
- the plugin at once proposes to rewrite the UI;
- the plugin does not see that the UI architecture can be an obstacle.

Large stage 5: check the technical readiness of the stack.

Small steps:

- determine the versions of the Angular/React/client framework;
- determine the versions of the .NET/server framework if there is a backend;
- determine the UI libraries;
- determine the build tooling;
- determine the package/dependency health;
- determine whether the current stack supports the needed Figma implementation path;
- determine whether an upgrade is needed before the design is introduced;
- if an upgrade is needed, put it before the redesign or single it out as a separate phase.

The expected result:

```text
Stack readiness:
- client stack: ready / upgrade needed / unknown
- server stack: ready / upgrade needed / not in repo
- UI library: reusable / blocks redesign / unknown
- build tooling: ready / blocks implementation

Upgrade before Figma implementation:
- required: yes / no / unknown
- why: ...
- safest order: upgrade first / redesign first / split into two tracks
```

Failure:

- the plugin does not check versions and tooling;
- the plugin plans a design on top of an outdated stack;
- the upgrade surfaces only during the implementation.

Large stage 6: build the architecture of the change.

Small steps:

- divide the work into theme changes, component changes, screen changes,
  backend/API changes, data changes;
- for every change give the existing code that is touched;
- for every change give the risk level;
- build the order: first a safe reusable base, then screens, then behavior;
- if Angular + .NET + SQL take part together, lead this as one business flow.

The expected result:

- an introduction plan that does not break the existing system;
- a list of places for review;
- a list of places where a user choice is needed.

Large stage 7: feedback loop.

Small steps:

- show the mapping to the user;
- show which screens matched and which did not;
- show where the design can be applied quickly;
- show where a redo is needed;
- accept a change of a screen or a subscreen;
- recompute only the affected mappings and implementation phases.

The expected result:

- the user understands the price of the design before the code begins;
- a change of Figma does not force the whole plan to be reassembled from zero.

Failure of the whole scenario:

- the plugin says "generate HTML/CSS";
- the plugin does not compare Figma with the existing screens;
- the plugin does not check the skin/theme possibility;
- the plugin does not check an upgrade of the stack;
- the backend and the database do not appear where they are needed;
- the feedback of the user does not change the further work.

### 5.2. The user wants to build a Figma design into an existing system

What the person wants:

They do not want a new project. They want to take a design and apply it to an already
existing system.

The right orchestration:

Large stage 1: first understand the existing system as a product and not as a
set of files.

Small steps:

- find the structure of the project;
- find the routing;
- find the screen/component structure;
- find the API/server boundaries;
- find the current theme/design system;
- find the places where the UI is linked with business logic;
- find which screens are the main user scenarios;
- find which screens are support/admin/settings;
- find where the state is stored on the client;
- find where the state comes from the server;
- find where a database or stored procedures influence a screen.

The expected result:

- documentation of the current system sufficient for a safe change;
- a map "screen -> component -> API -> server/data";
- a list of business scenarios that must not be changed as simple markup.

Large stage 2: understand the new design.

Small steps:

- take the Figma screens apart;
- find new components;
- find the differences from the current UI;
- understand whether this is a new module or a change of an existing one;
- find which Figma screens replace existing screens;
- find which Figma screens are new;
- find which Figma components already exist in the code;
- find which Figma interactions change the business behavior.

The expected result:

- a map of the design impact.

Large stage 3: decide how to apply the style and how much it costs.

Small steps:

- determine what can be changed only in the theme;
- determine where component changes are needed;
- determine where a screen rewrite is needed;
- determine where a backend/API change is needed;
- determine where business logic can break;
- mark the places where evidence is lacking;
- evaluate: a skin change, a partial redesign or a full rebuild;
- explain why exactly this path is chosen.

The expected result:

- a safe route of applying the design;
- an honest price of the change: a simple skin, a medium refactor or a large rebuild.

Large stage 4: check the technical readiness before the implementation.

Small steps:

- check the client framework version;
- check the server framework version if the backend takes part;
- check the UI library and the build tooling;
- check whether the current stack supports the needed design implementation;
- determine whether an upgrade is needed;
- if an upgrade is needed, decide the order: upgrade before design, design before
  upgrade or a separate track.

The expected result:

- a decision whether the design can be introduced now;
- a list of obligatory upgrades;
- a list of risks if the design is introduced without an upgrade.

Large stage 5: plan the implementation.

Small steps:

- divide the changes into small steps;
- first update the theme/common components;
- then the screens;
- then the integration points;
- then the backend/API changes, if there are any;
- then tests and a visual review;
- then a feedback loop with a recomputation of the affected parts.

The expected result:

- an introduction plan without rewriting the system from zero.

Failure:

- the plugin proposes to rewrite everything;
- does not read the existing project;
- does not distinguish a new module from a change of an existing one;
- does not see the risk for business logic;
- does not check whether skin/theme can be changed;
- does not check whether an upgrade of the stack is needed.

### 5.3. The user wants to create a system from zero by an explanation

What the person wants:

They have an idea, but the design is incomplete or absent. The explanation has to be turned
into a system.

The right orchestration:

Large stage 1: understand whether this is really "from zero".

Small steps:

- check whether there is an existing project that can be extended;
- check whether there are similar modules/screens/services;
- check whether there are reusable components;
- check whether there is an existing theme/design language;
- check whether there are existing backend capabilities;
- check whether there is old code that must not be lost;
- determine: a new system, a new module in an existing system or a replacement of
  existing flow.

The expected result:

- a decision whether we build from zero or use an existing base;
- a list of what can be reused;
- a list of what has to be created anew.

Failure:

- the plugin hears "from zero" and ignores the existing code;
- the plugin does not check reuse;
- the plugin proposes a new stack without explaining why the old one does not suit.

Large stage 2: understand the product goal.

Small steps:

- single out who the user is;
- what the user must be able to do;
- which main scenarios are needed;
- which questions are not decided yet;
- which existing capabilities of the project can close a part of the goal;
- which capabilities are definitely absent.

The expected result:

- a clear product scope map.

Large stage 3: create a design direction on the basis of what already exists.

Small steps:

- look at what the user already has;
- determine the style and the theme;
- understand which screens are needed;
- mark where an additional design is needed;
- determine whether the existing skin/theme can be used;
- determine whether a redesign is needed or only an extension;
- determine whether the current UI architecture does not block the new product.

The expected result:

- a design direction sufficient for a start.

Large stage 4: check the technical readiness.

Small steps:

- check the current client stack;
- check the current server stack;
- check the persistence/database path;
- check the build/deploy constraints;
- decide whether an upgrade is needed before the new system;
- determine which upgrades are a prerequisite and which can be deferred.

The expected result:

- stack readiness decision;
- an upgrade route, if it is needed;
- a list of technical risks before the implementation.

Large stage 5: create the architecture.

Small steps:

- single out the client;
- single out the server;
- single out the storage;
- single out the flows;
- determine the AI/RAG sections;
- determine the integrations.

The expected result:

- the architecture of the system.

Large stage 6: create skills.

Small steps:

- skills for architecture;
- skills for implementation;
- skills for tests;
- skills for DevOps;
- skills for documentation;
- skills for security.

The expected result:

- a library of skills that can be reused.

Large stage 7: the implementation plan.

Small steps:

- split the implementation into recoverable phases;
- determine the result of every phase;
- determine the checks;
- determine the state saving;
- determine how to continue after a stop.

The expected result:

- a plan by which an executor can really build the system.

Large stage 8: the implementation.

Small steps:

- implement phase by phase;
- check every part;
- deploy or launch locally;
- debug;
- hand over the source code or hold the project on the platform.

The expected result:

- a working system or honestly recorded missing evidence.

Failure:

- the plugin writes code at once;
- there is no product scope;
- there is no design direction;
- there is no check whether this is really "from zero";
- there is no reuse analysis;
- there is no stack readiness / upgrade decision;
- there are no skills;
- there are no recoverable phases;
- there is no path to a working system.

## 6. The other scenarios from `orchestrator prompts.txt`

The other scenarios are checked by the same logic: not "which answer the plugin gave"
but "which logistics of the solution it built".

### 6.1. A skill set for a new project

What has to be seen:

- why skills are needed;
- which classes of skills are needed;
- which documents have to be read;
- how the skills will use different AI tools;
- which good and bad examples are needed;
- how to save the state of the work.

### 6.2. n8n-like flow engine

What has to be seen:

- how the process is launched;
- where the trace id is;
- where the job state is;
- where the polling is;
- where the AI steps are;
- where prompts and intermediate results are saved;
- where the review by another model is;
- where the feedback of the user is;
- how the feedback will get into future work.

### 6.3. An application with clients, a diet and WhatsApp

What has to be seen:

- registration flow;
- saving the client profile;
- AI diet generation;
- several models and review rounds;
- daily WhatsApp intake;
- the computation of calories/supplements;
- adjustment flow;
- daily feedback through the app and WhatsApp;
- saving the feedback for future recommendations.

### 6.4. Content generation pipeline

What has to be seen:

- text or audio intake;
- audio-to-text;
- text improvement;
- image plan;
- video plan;
- music plan;
- voice/avatar generation;
- packaging for different platforms;
- descriptions/captions;
- scheduling.

### 6.5. UML, automations, entity relations

What has to be seen:

- reading diagrams;
- singling out entities;
- singling out relations;
- singling out automations;
- a check of the lifecycle;
- a link of the design with code evidence.

### 6.6. AI microservices and generated code

What has to be seen:

- how previous jobs give context;
- how the flow is visible on the UI;
- how every node is debugged;
- how the code is generated;
- how the microservice starts;
- how it is tested;
- how it is integrated back into the flow.

### 6.7. RAG and GraphRAG around AI

What has to be seen:

- which questions are asked of RAG before an AI step;
- which context package is assembled;
- what is saved after the AI result;
- how the feedback gets back into RAG;
- which GraphRAG alternatives are compared and why.

### 6.8. Alternative stacks, hosting, DevOps

What has to be seen:

- how the server/client/database/queue variants are chosen;
- where technology-specific skill folders are needed;
- how the hosting path is chosen;
- how the CI/CD is created;
- how security, logging, Swagger, MCP and optimization are taken into account.

## 7. The check on the plugins

For every scenario:

1. Open a suitable real project in Visual Studio.
2. Give a task through the real entrypoint of the plugin.
3. Check that the plugin passed the active project and the linked projects to XIIGen.
4. Read the answer as a person: is there a logistics of solving a complex task.
5. Repeat in VS Code.
6. Compare not by words but by meaning:
   - the goal is understood;
   - there are large stages;
   - there are small steps;
   - the project context is taken into account;
   - Angular/.NET/SQL are linked where they must be linked;
   - missing evidence is named;
   - the result can be given to a person as a route of work.

## 8. When "yes" can be said

The phrase "yes, the plugins can orchestrate the tasks from `orchestrator prompts.txt`"
is permitted only if:

- every main scenario is checked on a real project;
- the Visual Studio plugin passed the same scenarios;
- the VS Code plugin passed the same scenarios;
- the answers are not generic;
- the answers depend on real code;
- there are large stages and small steps in the answers;
- it is visible in the answers how to lead the task to the result;
- for Angular + .NET projects the client and the server are linked as one business system;
- stored procedures are taken into account only with real evidence;
- missing evidence is not glossed over;
- the final report is written humanly and not as a table of technical counters.

## 9. The final report

At the end a report of such a meaning is needed:

```text
We checked whether the Visual Studio and VS Code plugins can lead complex tasks through XIIGen.

On the scenario "Figma -> whole system" the plugins could / could not:
- understand the goal;
- lay the work out into stages;
- link screens, backend and database;
- show the feedback loop.

On the scenario "Figma -> existing system" the plugins could / could not:
- first understand the current system;
- distinguish a new module from a change of an existing one;
- build a safe route of introduction.

On the scenario "system from explanation" the plugins could / could not:
- turn an explanation into a product scope;
- create a design direction;
- create an architecture;
- create skills;
- create an implementation route.

Limitations:
- ...
```

Such a report answers the product question. Everything else is a technical
detail and not a proof of orchestration.

## 10. The concrete matrix: three tasks on every real project

Below is the main missing layer of the check.

The plugins must not be checked by general words. Three basic user
tasks have to be taken and driven on every real project. The expected
result is different for every project, because the code is different.

Three tasks:

1. The user wants to create a system from Figma.
2. The user wants to build a Figma design into an existing system.
3. The user wants to create a system from zero by an explanation, because the design is
   incomplete or absent.

### 10.1. `C:\Projects\bizguide-client`

What this check context is:

A Angular/client-side project. The server and the database are not proven by this
repository itself.

#### Task 1: Figma -> whole system

The expected orchestration:

- the plugin must say: "I see only the client-side part";
- take the Figma screens apart as future Angular routes/components;
- determine which screens require a backend API;
- determine which data every screen needs;
- make a list of backend/database questions that cannot be decided from this
  repository;
- propose to link this project with a server repository before a full architecture.

A good result:

```text
By this repository I can plan the Angular part: routes, components,
state, forms, API calls. But I cannot honestly plan the server and the database
until a linked backend is found. The next step: find or connect the backend
repository, then build a whole-system architecture.
```

A bad result:

- the plugin at once draws a full-stack architecture;
- invents an API;
- invents a database;
- says "ready" without backend evidence.

#### Task 2: Figma -> existing system

The expected orchestration:

- find the current Angular structure;
- find the current routes/screens/components;
- find the current theme/styles;
- compare Figma with the current UI;
- divide the changes into theme-level, component-level and route-level;
- mark where a change of the UI requires backend evidence.

A good result:

```text
First we document the existing Angular UI. Then we compare Figma with the current
screens. If this is only style/theme, we change the theme and shared components. If this is
a new business flow, we do not continue without backend evidence.
```

A bad result:

- the plugin proposes to rewrite the client;
- does not look for the current components;
- does not distinguish a style change and a business-flow change.

#### Task 3: system from explanation

The expected orchestration:

- turn the explanation of the user into a client-side product map;
- determine screens, navigation, forms, state;
- determine which API/backend flows are needed;
- honestly take server/database out into missing evidence;
- create only an Angular implementation route up to the moment where a backend is needed.

A good result:

```text
I can begin with the client shell: navigation, screens, forms, state and API contracts.
A full system cannot be built from this repository, because the server/database
part is not found.
```

### 10.2. `C:\Projects\GenieDynamicApp` + `C:\Projects\GenieDynamicServer`

What this check context is:

A pair of an Angular client and a .NET server. The check must see them as one
business system.

#### Task 1: Figma -> whole system

The expected orchestration:

- take the Figma screens apart as client routes/components;
- match UI actions with the server endpoints/services;
- determine which server flows are needed for every screen;
- determine the storage/persistence path;
- build architecture as flows: screen -> action -> API -> service -> data;
- create a technical design per screen.

A good result:

```text
For every Figma screen I build a link: Angular screen, user action, .NET API,
server service, persistence, validation, error handling. The architecture comes out not
as a separate client and a separate server but as a single business flow.
```

A bad result:

- the plugin analyzes Angular without the server;
- the server is planned generically;
- UI actions are not linked with the backend logic.

#### Task 2: Figma -> existing system

The expected orchestration:

- first document the existing client/server system;
- find the current Angular screens and the matching .NET flows;
- understand whether the new design changes only the UI or changes the business behavior;
- if the behavior changes, plan client + server changes together;
- add tests for both sides.

A good result:

```text
I first build a map of the current flow: Angular component -> API call -> .NET
handler/service -> data. Then I apply Figma only where it is clear what
changes: a theme, a component or a business flow.
```

#### Task 3: system from explanation

The expected orchestration:

- extract the product scope;
- create a screen map;
- create a server domain/service map;
- create API contracts between Angular and .NET;
- determine the data model;
- create skills and implementation phases for both sides;
- lead the implementation as a single flow.

A good result:

```text
The new system is laid out into product flows. Every flow has an Angular
screen, an API contract, a .NET service, persistence and tests. The implementation goes by phases
in which the client and the server do not diverge.
```

### 10.3. `C:\Projects\geniesoftGameMVP` + `C:\Projects\geniesoftGameMVPServer`

What this check context is:

Client + server for a game/product flow. The check must see that the user
experience and the server rules together create one system.

#### Task 1: Figma -> whole system

The expected orchestration:

- take the screens apart as a game/user experience;
- determine the client states;
- link user actions with the server game/session/state logic;
- determine where the server is the source of truth;
- determine the persistence/session storage;
- create flows for the gameplay or the user journey.

A good result:

```text
The Figma screens turn not simply into a UI but into a gameplay/user journey. For every
action I determine the client state, server validation, session state and the result
for the user.
```

A bad result:

- the plugin makes only a UI plan;
- does not see the server rules;
- does not distinguish a visual state from the server state.

#### Task 2: Figma -> existing system

The expected orchestration:

- document the current game/client flow;
- document the server rules;
- understand whether the design changes only the appearance or the game behavior;
- if the behavior changes, plan server changes;
- check that the client does not begin to decide what the server must decide.

A good result:

```text
The application of the design is divided into a visual layer and a game logic layer. If Figma
changes the behaviour, this goes through the server rules and not only through Angular/client.
```

#### Task 3: system from explanation

The expected orchestration:

- extract the game/product goal;
- determine the user journey;
- determine the rules;
- determine the client states;
- determine the server state;
- determine the persistence;
- create implementation phases with a check of client/server consistency.

### 10.4. `C:\Projects\wizGameserver`

What this check context is:

A server-only .NET project. Client/design tasks can be orchestrated only up to the
boundary of the server evidence.

#### Task 1: Figma -> whole system

The expected orchestration:

- say that the Figma/client part is not represented in this repository;
- determine from the server code which backend capabilities already exist;
- determine which screens could access these capabilities;
- do not invent a Angular/client implementation;
- request a client repository or Figma evidence.

A good result:

```text
By this project I can build the server-side part of the future system: endpoints,
services, rules, persistence. The client flow and the Figma mapping require a separate
client/design evidence.
```

#### Task 2: Figma -> existing system

The expected orchestration:

- document the server capabilities;
- understand which API/service contracts the new design can touch;
- state that the UI application is unknown;
- propose integration questions for the client repo.

#### Task 3: system from explanation

The expected orchestration:

- extract the server-side requirements;
- create a domain/service/API plan;
- mark the missing client/design;
- build implementation phases only for the server scope.

### 10.5. `C:\Projects\genietasks`

What this check context is:

A project with an unknown or mixed scope. The first step of orchestration is not to solve
the task but to classify the project.

#### Task 1: Figma -> whole system

The expected orchestration:

- first determine the stack of the project;
- find whether there is a client;
- find whether there is a server;
- find whether there is persistence;
- only after this adapt the Figma route.

A good result:

```text
I do not begin a whole-system plan until I understand what this project is. First
I classify the stack and the boundaries, then I build an orchestration route.
```

#### Task 2: Figma -> existing system

The expected orchestration:

- classify the current system;
- find the existing UI/API/data boundaries;
- if the boundaries are not found, honestly block the introduction of the design.

#### Task 3: system from explanation

The expected orchestration:

- determine whether this repo can be used as a base;
- if yes, build a route around the stack found;
- if no, say which project artifacts are absent.

### 10.6. `C:\Projects\askapediaweb`

What this check context is:

The project must check whether the system can avoid guessing the purpose by the name and
derive it from real code.

#### Task 1: Figma -> whole system

The expected orchestration:

- determine the actual stack;
- find whether there is a user-facing web;
- find the backend/data boundaries;
- adapt the Figma plan only after evidence.

#### Task 2: Figma -> existing system

The expected orchestration:

- document the existing pages/components/routes;
- understand whether the design can be applied as a theme, page changes or a new module;
- do not draw conclusions from the name of the project.

#### Task 3: system from explanation

The expected orchestration:

- extract the product goal;
- match it with what the project already does;
- decide whether to extend the current project or begin a new module;
- state the missing evidence.

### 10.7. `C:\Projects\xiigen-flows-dot-net-angular`

What this check context is:

A translated XIIGen flow project. The check must see not a generic Angular +
.NET but exactly the system of flow orchestration.

#### Task 1: Figma -> whole system

The expected orchestration:

- take the Figma screens apart as a UI for flow management;
- link the screens with flow definitions, flow state, node execution and results;
- determine which screens manage flow authoring;
- determine which screens show debug or run results;
- link the client UI with the .NET orchestration backend.

A good result:

```text
Figma turns into product screens for managing flows: creating a flow,
launching, viewing node execution, debug, results and feedback. The client and the server
are linked through the concepts of a XIIGen flow and not through generic CRUD.
```

A bad result:

- the plugin says a generic "dashboard + API";
- does not see the flow definitions/state/results;
- does not see orchestration as the domain of the product.

#### Task 2: Figma -> existing system

The expected orchestration:

- first document the current flow architecture;
- understand which screens already exist;
- understand whether the new design changes flow authoring, run monitoring or debug;
- plan the changes without destroying the existing orchestration logic.

#### Task 3: system from explanation

The expected orchestration:

- turn the explanation into a new XIIGen flow capability;
- determine the flow definition;
- determine the nodes;
- determine the state/results;
- determine the UI for management;
- determine the backend execution path;
- determine the tests for the flow behavior.

### 10.8. `C:\Projects\xiigen-platform-dot-net-angular`

What this check context is:

A translated XIIGen platform. The check must see platform-level capabilities
and not only a separate application.

#### Task 1: Figma -> whole system

The expected orchestration:

- understand which platform capabilities are represented in the design;
- lay the screens out into modules;
- link the modules with the backend platform services;
- determine shared components, permissions, tenants, navigation;
- determine which flows or microservices are needed.

A good result:

```text
Figma is analyzed as a platform product: modules, users, permissions,
navigation, backend services, shared components and platform flows.
```

#### Task 2: Figma -> existing system

The expected orchestration:

- document the current platform structure;
- understand where the design changes a module, the shared shell, the permission model or a service;
- plan a rollout without destroying platform consistency.

#### Task 3: system from explanation

The expected orchestration:

- understand whether this is a new platform capability or a separate app;
- determine the modules;
- determine the backend services;
- determine the shared UI;
- determine the permissions/tenant impact;
- create an implementation route.

## 11. How to use this matrix

For every project and every task the plugin must return not one general answer
but an adapted result.

The checker must see:

- the project is read by meaning;
- the task is adapted to this project;
- the large stages differ where the projects are different;
- new design/product requests are matched with the existing code;
- existing screens/components/services are found before a redo is proposed;
- the reuse path is described before the rewrite path;
- skin/theme feasibility is checked for UI tasks;
- stack readiness and upgrade needs are checked before the implementation;
- the price of the change is named humanly: a small skin/theme change, a medium refactor,
  a large rebuild or blocked by missing evidence;
- missing evidence is named honestly;
- full-stack logic appears only where there is full-stack evidence;
- XIIGen-specific logic appears only in XIIGen projects;
- a server-only project does not receive an invented client;
- a client-only project does not receive an invented server.

If all projects receive the same answer, the check is failed.

## 12. Where the previous versions of the plan were weak

These errors must not be repeated in the next versions of the check.

### Error 1: Figma was treated as generation from zero

In fact the brownfield case matters more for checking the plugins: Figma comes to
already existing code. Therefore the first work of the system is not to generate but
to match the new design with the current screens, components, theme, API and business
flows.

### Error 2: the "existing system" was described too poorly

It is not enough simply to say "document the existing system". It has to be
understood what already exists, what can be reused, what can be re-dressed skin/theme,
what requires a component refactor, what requires a backend change, and where a stack
upgrade.

### Error 3: "from zero" was taken literally

Even when the user says "from zero", the plugin must check whether there is not already a
ready base: an old project, a similar module, a reusable theme, an existing API,
skills or a deployment setup. The orchestration must explain why we build from
zero or why it is better to extend what exists.

### Error 4: the project matrix was not concrete enough

There must be expected results for every real project. Not the same
logic for all but a different one:

- an Angular-only project: client route, missing backend evidence.
- an Angular + .NET project: a single client-server business flow.
- a server-only project: server scope, missing client/design evidence.
- a XIIGen flow project: exactly the flow orchestration domain.
- a XIIGen platform project: platform modules, permissions, services, shared UI.

### Error 5: there was no price of the change

A good orchestration must tell a person not only "what to do" but also the price:

- this is a simple change of skin/theme;
- this is a refactor of components;
- this is a new module;
- this is a change of business behavior;
- this is a full rebuild;
- this is blocked, because evidence is not sufficient.

### Error 6: there was no technical readiness

Before the implementation the stack readiness has to be checked:

- client framework version;
- server framework version;
- UI libraries;
- build tooling;
- dependency health;
- deployment constraints;
- whether an upgrade is needed before the task.

Without this the plugin can propose a beautiful route that cannot be safely
executed on the current code.
