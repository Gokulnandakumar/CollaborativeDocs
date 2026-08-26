import { Component, Input, Output, EventEmitter, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { VersionHistoryService } from '../../../core/services/version-history.service';
import { DocumentVersionDto } from '../../../core/models/models';

@Component({
  selector: 'app-version-history-panel',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="history-panel">
      <div class="panel-header">
        <h3>Version History</h3>
        <button (click)="onClose.emit()" class="btn-close">✕</button>
      </div>

      <div class="panel-body">
        <div *ngIf="isLoading()" class="loading-text">Loading revisions...</div>

        <div *ngIf="!isLoading() && versions().length === 0" class="empty-text">
          No revision history found.
        </div>

        <div *ngIf="!isLoading() && versions().length > 0" class="version-list">
          <div
            *ngFor="let version of versions()"
            class="version-item"
            [class.selected]="selectedVersion?.id === version.id"
            (click)="selectVersion(version)"
          >
            <div class="version-item-header">
              <span class="v-tag">v{{ version.versionNumber }}</span>
              <span class="v-time">{{ version.createdAt | date:'short' }}</span>
            </div>
            <div class="v-preview">{{ getSnippet(version.content) }}</div>
            <button
              *ngIf="canRestore"
              (click)="restoreVersion(version); $event.stopPropagation()"
              class="btn-restore"
            >
              Restore this version
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .history-panel {
      width: 320px;
      height: 100%;
      background: #1e293b;
      border-left: 1px solid #334155;
      display: flex;
      flex-direction: column;
    }
    .panel-header {
      padding: 1rem 1.25rem;
      border-bottom: 1px solid #334155;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    h3 { margin: 0; font-size: 1rem; color: #f8fafc; }
    .btn-close {
      background: transparent;
      border: none;
      color: #94a3b8;
      cursor: pointer;
      font-size: 1.1rem;
    }
    .btn-close:hover { color: #f8fafc; }
    .panel-body {
      flex: 1;
      overflow-y: auto;
      padding: 1rem;
    }
    .loading-text, .empty-text {
      text-align: center;
      color: #94a3b8;
      font-size: 0.875rem;
      margin-top: 2rem;
    }
    .version-item {
      background: #0f172a;
      border: 1px solid #334155;
      border-radius: 8px;
      padding: 0.85rem;
      margin-bottom: 0.75rem;
      cursor: pointer;
      transition: border-color 0.2s;
    }
    .version-item:hover, .version-item.selected {
      border-color: #38bdf8;
    }
    .version-item-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 0.5rem;
    }
    .v-tag {
      font-weight: 700;
      font-size: 0.8rem;
      background: rgba(56, 189, 248, 0.15);
      color: #38bdf8;
      padding: 0.15rem 0.45rem;
      border-radius: 4px;
    }
    .v-time {
      font-size: 0.75rem;
      color: #94a3b8;
    }
    .v-preview {
      font-size: 0.8rem;
      color: #cbd5e1;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
      margin-bottom: 0.5rem;
    }
    .btn-restore {
      width: 100%;
      padding: 0.4rem;
      background: #334155;
      border: 1px solid #475569;
      color: #f8fafc;
      border-radius: 6px;
      font-size: 0.75rem;
      cursor: pointer;
      font-weight: 500;
    }
    .btn-restore:hover {
      background: #0284c7;
      border-color: #0284c7;
    }
  `]
})
export class VersionHistoryPanelComponent implements OnInit {
  @Input() public documentId: string = '';
  @Input() public canRestore: boolean = false;
  @Output() public onClose = new EventEmitter<void>();
  @Output() public onRestore = new EventEmitter<number>();
  @Output() public onSelectVersion = new EventEmitter<DocumentVersionDto>();

  public versions = signal<DocumentVersionDto[]>([]);
  public isLoading = signal(true);
  public selectedVersion: DocumentVersionDto | null = null;

  constructor(private versionHistoryService: VersionHistoryService) {}

  public ngOnInit(): void {
    this.loadVersions();
  }

  public loadVersions(): void {
    if (!this.documentId) return;
    this.isLoading.set(true);
    this.versionHistoryService.getVersions(this.documentId).subscribe({
      next: (res) => {
        this.versions.set(res);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false)
    });
  }

  public selectVersion(version: DocumentVersionDto): void {
    this.selectedVersion = version;
    this.onSelectVersion.emit(version);
  }

  public restoreVersion(version: DocumentVersionDto): void {
    this.onRestore.emit(version.versionNumber);
  }

  public getSnippet(text: string): string {
    if (!text) return '(Empty revision)';
    return text.replace(/[\n\r]+/g, ' ').slice(0, 50);
  }
}
