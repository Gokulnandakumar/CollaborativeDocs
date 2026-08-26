import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { DocumentService } from '../../core/services/document.service';
import { DocumentSummaryDto, PagedResult } from '../../core/models/models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="dashboard-layout">
      <!-- Navbar -->
      <header class="navbar">
        <div class="nav-left">
          <span class="logo-icon">📝</span>
          <span class="logo-title">CollaborativeDocs</span>
        </div>
        <div class="nav-right">
          <div class="user-badge">
            <span class="avatar">{{ userInitials() }}</span>
            <span class="username">{{ authService.currentUser()?.displayName }}</span>
          </div>
          <button (click)="authService.logout()" class="btn-secondary">Sign Out</button>
        </div>
      </header>

      <!-- Main Content -->
      <main class="main-content">
        <div class="dashboard-header">
          <div>
            <h1>My Documents</h1>
            <p class="subtitle">Access and collaborate on your Markdown documents in real-time</p>
          </div>
          <button (click)="openCreateModal()" class="btn-primary">
            + New Document
          </button>
        </div>

        <!-- Document List -->
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading your documents...</p>
        </div>

        <div *ngIf="!isLoading() && documents().length === 0" class="empty-state">
          <div class="empty-icon">📄</div>
          <h3>No documents yet</h3>
          <p>Create your first Markdown document to start collaborating!</p>
          <button (click)="openCreateModal()" class="btn-primary" style="margin-top: 1rem;">
            Create Document
          </button>
        </div>

        <div *ngIf="!isLoading() && documents().length > 0" class="document-grid">
          <div *ngFor="let doc of documents()" class="doc-card" (click)="openDocument(doc.id)">
            <div class="doc-card-header">
              <span class="doc-icon">📄</span>
              <span class="role-badge" [ngClass]="getRoleClass(doc.userPermission)">
                {{ getRoleName(doc.userPermission) }}
              </span>
            </div>
            <h3 class="doc-title">{{ doc.title }}</h3>
            <div class="doc-meta">
              <span>Version {{ doc.currentVersion }}</span>
              <span>•</span>
              <span>{{ doc.updatedAt | date:'MMM d, y, h:mm a' }}</span>
            </div>
          </div>
        </div>
      </main>

      <!-- Create Document Modal -->
      <div *ngIf="showModal()" class="modal-backdrop">
        <div class="modal-card">
          <h2>Create New Document</h2>
          <div class="form-group">
            <label for="newTitle">Document Title</label>
            <input
              type="text"
              id="newTitle"
              [(ngModel)]="newDocTitle"
              placeholder="e.g. System Architecture Spec"
              autofocus
            />
          </div>
          <div class="modal-actions">
            <button (click)="closeCreateModal()" class="btn-secondary">Cancel</button>
            <button (click)="createDocument()" class="btn-primary" [disabled]="!newDocTitle.trim() || isCreating()">
              <span *ngIf="!isCreating()">Create</span>
              <span *ngIf="isCreating()">Creating...</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .dashboard-layout {
      min-height: 100vh;
      background: #0f172a;
      color: #f8fafc;
      font-family: system-ui, -apple-system, sans-serif;
    }
    .navbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 1rem 2rem;
      background: #1e293b;
      border-bottom: 1px solid #334155;
    }
    .nav-left {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      font-size: 1.25rem;
      font-weight: 700;
    }
    .nav-right {
      display: flex;
      align-items: center;
      gap: 1.25rem;
    }
    .user-badge {
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
    .avatar {
      width: 34px;
      height: 34px;
      background: #0284c7;
      color: white;
      font-weight: 700;
      font-size: 0.85rem;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
    }
    .main-content {
      max-width: 1200px;
      margin: 0 auto;
      padding: 2.5rem 2rem;
    }
    .dashboard-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 2rem;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    .subtitle {
      color: #94a3b8;
      margin-top: 0.25rem;
      font-size: 0.9rem;
    }
    .btn-primary {
      padding: 0.65rem 1.25rem;
      background: #0284c7;
      color: white;
      border: none;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
      font-size: 0.95rem;
      transition: background 0.2s;
    }
    .btn-primary:hover:not(:disabled) {
      background: #0369a1;
    }
    .btn-primary:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }
    .btn-secondary {
      padding: 0.5rem 1rem;
      background: transparent;
      border: 1px solid #475569;
      color: #cbd5e1;
      border-radius: 8px;
      cursor: pointer;
      font-size: 0.875rem;
    }
    .btn-secondary:hover {
      background: #334155;
    }
    .document-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: 1.5rem;
    }
    .doc-card {
      background: #1e293b;
      border: 1px solid #334155;
      border-radius: 12px;
      padding: 1.5rem;
      cursor: pointer;
      transition: transform 0.2s, border-color 0.2s, box-shadow 0.2s;
    }
    .doc-card:hover {
      transform: translateY(-2px);
      border-color: #38bdf8;
      box-shadow: 0 10px 15px -3px rgba(0, 0, 0, 0.3);
    }
    .doc-card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1rem;
    }
    .doc-icon {
      font-size: 1.5rem;
    }
    .role-badge {
      font-size: 0.75rem;
      font-weight: 600;
      padding: 0.2rem 0.6rem;
      border-radius: 9999px;
      text-transform: uppercase;
    }
    .role-badge.owner { background: rgba(56, 189, 248, 0.2); color: #38bdf8; }
    .role-badge.editor { background: rgba(52, 211, 153, 0.2); color: #34d399; }
    .role-badge.viewer { background: rgba(148, 163, 184, 0.2); color: #94a3b8; }
    .doc-title {
      font-size: 1.15rem;
      margin: 0 0 0.75rem 0;
      color: #f8fafc;
    }
    .doc-meta {
      display: flex;
      gap: 0.5rem;
      color: #94a3b8;
      font-size: 0.8rem;
    }
    .empty-state {
      text-align: center;
      padding: 4rem 2rem;
      background: #1e293b;
      border-radius: 12px;
      border: 1px dashed #334155;
    }
    .empty-icon { font-size: 3rem; margin-bottom: 1rem; }
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(0, 0, 0, 0.7);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
    }
    .modal-card {
      background: #1e293b;
      border: 1px solid #334155;
      border-radius: 12px;
      padding: 2rem;
      width: 100%;
      max-width: 440px;
    }
    .modal-card h2 { margin: 0 0 1.25rem 0; font-size: 1.25rem; }
    .form-group label { display: block; font-size: 0.875rem; margin-bottom: 0.5rem; color: #cbd5e1; }
    .form-group input {
      width: 100%;
      box-sizing: border-box;
      padding: 0.75rem 1rem;
      background: #0f172a;
      border: 1px solid #334155;
      border-radius: 8px;
      color: #f8fafc;
      outline: none;
    }
    .modal-actions {
      display: flex;
      justify-content: flex-end;
      gap: 0.75rem;
      margin-top: 1.75rem;
    }
  `]
})
export class DashboardComponent implements OnInit {
  public documents = signal<DocumentSummaryDto[]>([]);
  public isLoading = signal(true);
  public showModal = signal(false);
  public isCreating = signal(false);
  public newDocTitle = '';

  constructor(
    public authService: AuthService,
    private documentService: DocumentService,
    private router: Router
  ) {}

  public ngOnInit(): void {
    this.loadDocuments();
  }

  public userInitials(): string {
    const name = this.authService.currentUser()?.displayName || 'User';
    return name.slice(0, 2).toUpperCase();
  }

  public loadDocuments(): void {
    this.isLoading.set(true);
    this.documentService.getUserDocuments().subscribe({
      next: (res) => {
        this.documents.set(res.items);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false)
    });
  }

  public openCreateModal(): void {
    this.newDocTitle = '';
    this.showModal.set(true);
  }

  public closeCreateModal(): void {
    this.showModal.set(false);
  }

  public createDocument(): void {
    if (!this.newDocTitle.trim()) return;

    this.isCreating.set(true);
    this.documentService.createDocument(this.newDocTitle.trim()).subscribe({
      next: (doc) => {
        this.isCreating.set(false);
        this.closeCreateModal();
        this.router.navigate(['/editor', doc.id]);
      },
      error: () => this.isCreating.set(false)
    });
  }

  public openDocument(id: string): void {
    this.router.navigate(['/editor', id]);
  }

  public getRoleName(perm: number): string {
    switch (perm) {
      case 2: return 'Owner';
      case 1: return 'Editor';
      default: return 'Viewer';
    }
  }

  public getRoleClass(perm: number): string {
    switch (perm) {
      case 2: return 'owner';
      case 1: return 'editor';
      default: return 'viewer';
    }
  }
}
