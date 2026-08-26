# ADR-006: SignalR with Redis Backplane for Scale-Out

## Status
Accepted

## Context
When running multiple ASP.NET Core API pods behind a Kubernetes Service or Load Balancer, WebSocket connections from different users (e.g. Alice on Pod 1 and Bob on Pod 2) land on different server instances. In default SignalR, Pod 1 cannot broadcast messages to clients connected to Pod 2 without a multi-server communication mechanism.

## Decision
We configure **ASP.NET Core SignalR with a Redis Backplane** (`Microsoft.AspNetCore.SignalR.StackExchangeRedis`).
- When Pod 1 sends an update to group `Document:{documentId}`, SignalR publishes the message to Redis Pub/Sub.
- Redis fans out the message to all subscribed API pods.
- Pod 2 receives the Redis message and forwards it down its local WebSocket connections to Bob.

## Alternatives Considered
- **Sticky Sessions (Session Affinity)**: Forces all users in a document room to connect to the same pod.
  - *Cons*: Prevents proper load distribution, causes hot pods when one document has hundreds of viewers, and breaks if that single pod crashes.
- **Azure SignalR Service**: Fully managed, but couples the architecture to Azure proprietary cloud services; Redis Backplane allows cloud-agnostic and on-premise Kubernetes deployment.

## Consequences & Trade-offs
- **Positive**: Stateless API pods, seamless horizontal scaling across Kubernetes replicas, zero single-pod bottlenecks.
- **Negative**: Adds small Redis network serialization hop (~1-2ms) per broadcast message.

## Interview Talking Points (SDE-2)
- **Question**: *"What happens to WebSocket broadcasts when an application scales out horizontally to 10 pods?"*
- **Answer**: *"By default, a server only knows about its local WebSocket connections. We introduce a Redis Backplane: when any pod broadcasts to a SignalR group, it publishes the payload to a Redis Pub/Sub channel. All pods subscribe to Redis channels and push messages to their respective connected clients, achieving transparent multi-node fan-out."*
