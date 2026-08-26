import { Component, Input, Output, EventEmitter, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DocumentService } from '../../../core/services/document.service';
import { CollaboratorDto } from '../../../core/models/models';

@Component({
  selector: 'app-share-modal',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="modal-backdrop">
      <div class="modal-card">
        <div class="modal-header">
          <h2>Share Document</h2>
          <button (click)="onClose.emit()" class="btn-close">✕</button>
        </div>

        <div *ngIf="errorMessage()" class="alert-box error">
          {{ errorMessage() }}
        </div>

        <div class="invite-section">
          <div class="input-row">
            <input
              type="email"
              [(ngModel)]="email"
              placeholder="colleague@example.com"
              [disabled]="isSharing()"
            />
            <select [(ngModel)]="permission" [disabled]="isSharing()">
              <option [value]="0">Viewer</option>
              <option [value]="1">Editor</option>
              <option [value]="2">Owner</option>
            </select>
            <button (click)="share()" class="btn-primary" [disabled]="!email.trim() || isSharing()">
              {{ isSharing() ? 'Adding...' : 'Invite' }}
            </button>
          </div>
        </div>

        <div class="collaborators-list">
          <h4>People with access</h4>
          <div *ngFor="let c of collaborators" class="collab-row">
            <div class="collab-info">
              <span class="collab-name">{{ c.displayName || c.email }}</span>
              <span class="collab-email">{{ c.email }}</span>
            </div>
            <div class="collab-role">
              <span class="role-tag">{{ getRoleName(c.permission) }}</span>
              <button
                *ngIf="c.permission !== 2"
                (click)="remove(c.userId)"
                class="btn-remove"
                title="Revoke access"
              >
                🗑
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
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
      max-width: 500px;
      color: #f8fafc;
    }
    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
    }
    h2 { margin: 0; font-size: 1.25rem; }
    .btn-close {
      background: transparent;
      border: none;
      color: #94a3b8;
      cursor: pointer;
      font-size: 1.2rem;
    }
    .input-row {
      display: flex;
      gap: 0.5rem;
      margin-bottom: 1.5rem;
    }
    input, select {
      padding: 0.65rem 0.85rem;
      background: #0f172a;
      border: 1px solid #334155;
      border-radius: 8px;
      color: #f8fafc;
      outline: none;
    }
    input { flex: 1; }
    .btn-primary {
      padding: 0.65rem 1rem;
      background: #0284c7;
      color: white;
      border: none;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
    }
    .btn-primary:hover:not(:disabled) { background: #0369a1; }
    .collaborators-list h4 {
      font-size: 0.85rem;
      text-transform: uppercase;
      color: #94a3b8;
      margin-bottom: 0.75rem;
    }
    .collab-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 0.6rem 0;
      border-bottom: 1px solid #334155;
    }
    .collab-info { display: flex; flex-direction: column; }
    .collab-name { font-size: 0.9rem; font-weight: 500; }
    .collab-email { font-size: 0.75rem; color: #94a3b8; }
    .collab-role { display: flex; align-items: center; gap: 0.5rem; }
    .role-tag {
      font-size: 0.75rem;
      background: #334155;
      padding: 0.2rem 0.5rem;
      border-radius: 4px;
      color: #cbd5e1;
    }
    .btn-remove {
      background: transparent;
      border: none;
      color: #ef4444;
      cursor: pointer;
      font-size: 0.9rem;
    }
    .alert-box.error {
      background: rgba(239, 68, 68, 0.15);
      border: 1px solid #ef4444;
      color: #fca5a5;
      padding: 0.5rem 0.75rem;
      border-radius: 6px;
      font-size: 0.85rem;
      margin-bottom: 1rem;
    }
  `]
})
export class ShareModalComponent {
  @Input() public documentId: string = '';
  @Input() public collaborators: CollaboratorDto[] = [];
  @Output() public onClose = new EventEmitter<void>();
  @Output() public onCollaboratorsUpdated = new EventEmitter<void>();

  public email = '';
  public permission = 1; // Editor default
  public isSharing = signal(false);
  public errorMessage = signal<string | null>(null);

  constructor(private documentService: DocumentService) {}

  public share(): void {
    if (!this.email.trim()) return;

    this.isSharing.set(true);
    this.errorMessage.set(null);

    this.documentService.shareDocument(this.documentId, this.email.trim(), Number(this.permission)).subscribe({
      next: () => {
        this.isSharing.set(false);
        this.email = '';
        this.onCollaboratorsUpdated.emit();
      },
      error: (err) => {
        this.isSharing.set(false);
        this.errorMessage.set(err.error?.detail || 'Failed to share document. Please ensure the user is registered.');
      }
    });
  }

  public remove(userId: string): void {
    this.documentService.removeCollaborator(this.documentId, userId).subscribe({
      next: () => this.onCollaboratorsUpdated.emit(),
      error: (err) => this.errorMessage.set(err.error?.detail || 'Failed to remove collaborator.')
    });
  }

  public getRoleName(perm: number): string {
    switch (perm) {
      case 2: return 'Owner';
      case 1: return 'Editor';
      default: return 'Viewer';
    }
  }
}
