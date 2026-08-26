# ADR-009: Kubernetes Deployment, Stateless API Pods & HPA

## Status
Accepted

## Context
Production workloads exhibit variable traffic spikes (e.g. business hours vs off-hours). Monolithic servers deployed on static VMs lead to either resource waste or outages during unexpected load surges.

## Decision
We package the ASP.NET Core application into multi-stage, hardened Docker images and orchestrate deployment using **Kubernetes**:
- **Stateless API Tier**: API pods hold no persistent session state (state is delegated to Redis and SQL Server). Any pod can service any REST request or participate in SignalR broadcasts.
- **Horizontal Pod Autoscaler (HPA)**: Automatically scales API replicas between 2 and 10 based on CPU (>70%) and Memory (>75%) utilization.
- **Liveness & Readiness Probes**: Kubernetes health checks ensure unready pods receive no traffic until database/Redis connections succeed, and deadlocked pods are automatically restarted.
- **Pod Disruption Budgets (PDB)**: Guarantees zero downtime during rolling upgrades.

## Alternatives Considered
- **Bare Metal / Single VM Deployment**: Lacks auto-healing, rolling updates, automated scaling, and zero-downtime blue/green deployment.

## Consequences & Trade-offs
- **Positive**: High resilience, automated recovery from process crashes, dynamic cost optimization via autoscaling.
- **Negative**: Requires Kubernetes manifest management and containerized build pipelines.

## Interview Talking Points (SDE-2)
- **Question**: *"How does Kubernetes know whether a newly deployed pod is ready to receive SignalR traffic?"*
- **Answer**: *"We configure a `readinessProbe` targeting `/health/ready`, which checks EF Core database connectivity and Redis ping. Kubernetes will not route traffic to the pod until the readiness probe returns 200 OK. If a pod deadlocks, the `livenessProbe` at `/health/live` fails, triggering Kubernetes to terminate and restart the pod."*
