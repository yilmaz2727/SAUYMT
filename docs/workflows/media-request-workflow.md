# Media request workflow

The source owner opens a request from an event, competition/team or sponsor source link; general content requires an explicit committee and academic term. Source scope is derived and cannot be moved by editing a request. An operation key makes sequential retries return the same request.

```mermaid
flowchart LR
 Source[Authorized source owner] --> Request[Typed media request]
 Request --> Manager[Media leader assigns current members]
 Manager --> Design[Designer creates version and uploads files]
 Design --> Review[Submit immutable version for review]
 Review --> Revise[Revision requested]
 Revise --> Design
 Review --> Approved[Final version approved]
 Approved --> Plan[Separate platform plans]
 Plan --> Published[Actual date and URL recorded]
 Published --> Sync[Checklist and obligation proof synchronized]
```

Kanban moves use the same server operations as keyboard forms. Review, final approval and publication are available through their dedicated operations, so dragging cannot bypass evidence or version checks.

