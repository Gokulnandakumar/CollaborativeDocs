import { Component, OnInit, OnDestroy, signal, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';

import { DocumentService } from '../../core/services/document.service';
import { CollaborationService } from '../../core/services/collaboration.service';
import { AuthService } from '../../core/services/auth.service';
import { VersionHistoryService } from '../../core/services/version-history.service';
import { DocumentDto, DocumentVersionDto } from '../../core/models/models';

import { CollaboratorsBarComponent } from './components/collaborators-bar.component';
import { MarkdownPreviewComponent } from './components/markdown-preview.component';
import { VersionHistoryPanelComponent } from './components/version-history-panel.component';
import { ShareModalComponent } from './components/share-modal.component';

@Component({
  selector: 'app-document-editor',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    CollaboratorsBarComponent,
    MarkdownPreviewComponent,
    VersionHistoryPanelComponent,
    ShareModalComponent
  ],
  template: `
    <div class="editor-layout">
      <!-- Top Action Bar -->
      <header class="editor-header">
        <div class="header-left">
          <button (click)="goBack()" class="btn-back" title="Back to Dashboard">←</button>
          <div class="title-container">
            <input
              *ngIf="canEdit()"
              type="text"
              class="doc-title-input"
              [(ngModel)]="documentTitle"
              (blur)="onTitleBlur()"
              (keydown.enter)="onTitleBlur()"
            />
            <span *ngIf="!canEdit()" class="doc-title-static">{{ documentTitle }}</span>
            <span class="save-indicator">{{ saveStatus() }}</span>
          </div>
        </div>

        <div class="header-right">
          <!-- Active Collaborators Bar -->
          <app-collaborators-bar [users]="collabService.activeUsers()"></app-collaborators-bar>

          <button (click)="toggleHistory()" class="btn-secondary" [class.active]="showHistory()">
            🕒 History
          </button>

          <button *ngIf="isOwner()" (click)="showShareModal.set(true)" class="btn-primary">
            👥 Share
          </button>
        </div>
      </header>

      <!-- Main Workspace (Editor + Live Preview + Side Panel) -->
      <div class="workspace">
        <div class="split-pane">
          <!-- Left: Markdown Code Editor -->
          <div class="editor-pane">
            <div class="pane-label">MARKDOWN</div>
            <textarea
              class="markdown-textarea"
              [(ngModel)]="editorContent"
              (ngModelChange)="onContentChange($event)"
              (keyup)="onCursorActivity($event)"
              (click)="onCursorActivity($event)"
              [disabled]="!canEdit()"
              placeholder="Start typing markdown here..."
            ></textarea>
          </div>

          <!-- Right: Live Sanitized Preview -->
          <div class="preview-pane">
            <div class="pane-label">PREVIEW</div>
            <app-markdown-preview [markdownText]="previewContent()"></app-markdown-preview>
          </div>
        </div>

        <!-- Sliding Version History Panel -->
        <app-version-history-panel
          *ngIf="showHistory() && currentDoc"
          [documentId]="currentDoc.id"
          [canRestore]="isOwner()"
          (onClose)="showHistory.set(false)"
          (onSelectVersion)="onHistoricalVersionSelected($event)"
          (onRestore)="onRestoreVersion($event)"
        ></app-version-history-panel>
      </div>

      <!-- Share Modal -->
      <app-share-modal
        *ngIf="showShareModal() && currentDoc"
        [documentId]="currentDoc.id"
        [collaborators]="currentDoc.collaborators"
        (onClose)="showShareModal.set(false)"
        (onCollaboratorsUpdated)="refreshDocument()"
      ></app-share-modal>
    </div>
  `,
  styles: [`
    .editor-layout {
      display: flex;
      flex-direction: column;
      height: 100vh;
      background: #0f172a;
      color: #f8fafc;
      font-family: system-ui, -apple-system, sans-serif;
      overflow: hidden;
    }
    .editor-header {
      height: 60px;
      padding: 0 1.5rem;
      background: #1e293b;
      border-bottom: 1px solid #334155;
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-shrink: 0;
    }
    .header-left {
      display: flex;
      align-items: center;
      gap: 1rem;
    }
    .btn-back {
      background: transparent;
      border: 1px solid #475569;
      color: #cbd5e1;
      border-radius: 6px;
      padding: 0.35rem 0.65rem;
      cursor: pointer;
      font-size: 1rem;
    }
    .btn-back:hover { background: #334155; }
    .title-container {
      display: flex;
      align-items: center;
      gap: 0.75rem;
    }
    .doc-title-input {
      font-size: 1.15rem;
      font-weight: 600;
      color: #f8fafc;
      background: transparent;
      border: 1px solid transparent;
      border-radius: 6px;
      padding: 0.25rem 0.5rem;
      outline: none;
      transition: border-color 0.2s;
    }
    .doc-title-input:hover, .doc-title-input:focus {
      border-color: #475569;
      background: #0f172a;
    }
    .doc-title-static {
      font-size: 1.15rem;
      font-weight: 600;
    }
    .save-indicator {
      font-size: 0.75rem;
      color: #94a3b8;
    }
    .header-right {
      display: flex;
      align-items: center;
      gap: 1rem;
    }
    .btn-primary {
      padding: 0.5rem 1rem;
      background: #0284c7;
      color: white;
      border: none;
      border-radius: 6px;
      font-weight: 600;
      cursor: pointer;
      font-size: 0.85rem;
    }
    .btn-primary:hover { background: #0369a1; }
    .btn-secondary {
      padding: 0.5rem 0.85rem;
      background: transparent;
      border: 1px solid #475569;
      color: #cbd5e1;
      border-radius: 6px;
      cursor: pointer;
      font-size: 0.85rem;
    }
    .btn-secondary:hover, .btn-secondary.active {
      background: #334155;
      color: #38bdf8;
    }
    .workspace {
      flex: 1;
      display: flex;
      overflow: hidden;
    }
    .split-pane {
      flex: 1;
      display: flex;
      overflow: hidden;
    }
    .editor-pane, .preview-pane {
      flex: 1;
      display: flex;
      flex-direction: column;
      overflow: hidden;
      position: relative;
    }
    .editor-pane {
      border-right: 1px solid #334155;
      background: #0b1329;
    }
    .preview-pane {
      background: #0f172a;
    }
    .pane-label {
      padding: 0.35rem 1rem;
      font-size: 0.7rem;
      font-weight: 700;
      letter-spacing: 0.05em;
      color: #64748b;
      background: #090f1d;
      border-bottom: 1px solid #1e293b;
    }
    .markdown-textarea {
      flex: 1;
      width: 100%;
      background: transparent;
      border: none;
      outline: none;
      color: #f1f5f9;
      font-family: 'JetBrains Mono', 'Fira Code', Menlo, Consolas, monospace;
      font-size: 0.95rem;
      line-height: 1.6;
      padding: 1.5rem 2rem;
      resize: none;
      box-sizing: border-box;
    }
  `]
})
export class DocumentEditorComponent implements OnInit, OnDestroy {
  public currentDoc: DocumentDto | null = null;
  public documentTitle: string = '';
  public editorContent: string = '';
  public previewContent = signal<string>('');
  public saveStatus = signal<string>('All changes saved');
  public showHistory = signal<boolean>(false);
  public showShareModal = signal<boolean>(false);

  private autoSave$ = new Subject<string>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    public collabService: CollaborationService,
    private documentService: DocumentService,
    private versionHistoryService: VersionHistoryService,
    public authService: AuthService
  ) {}

  public ngOnInit(): void {
    const docId = this.route.snapshot.paramMap.get('id');
    if (docId) {
      this.loadDocument(docId);
    }

    // Debounced autosave (triggers 2.5 seconds after typing ceases)
    this.autoSave$.pipe(
      debounceTime(2500),
      distinctUntilChanged()
    ).subscribe(content => {
      this.persistContent(content);
    });
  }

  public ngOnDestroy(): void {
    this.collabService.disconnect();
  }

  public loadDocument(id: string): void {
    this.saveStatus.set('Loading document...');
    this.documentService.getDocument(id).subscribe({
      next: (doc) => {
        this.currentDoc = doc;
        this.documentTitle = doc.title;
        this.editorContent = doc.markdownText;
        this.previewContent.set(doc.markdownText);
        this.saveStatus.set('All changes saved');

        // Connect real-time collaboration hub & Y.js
        this.collabService.connectAndJoin(doc.id, doc.markdownText);

        // Bind Y.Doc changes to local textarea
        this.collabService.ydoc?.on('update', () => {
          if (this.collabService.ytext) {
            const currentYText = this.collabService.ytext.toString();
            if (this.editorContent !== currentYText) {
              this.editorContent = currentYText;
              this.previewContent.set(currentYText);
            }
          }
        });
      },
      error: (err) => {
        alert(err.error?.detail || 'Failed to load document.');
        this.router.navigate(['/dashboard']);
      }
    });
  }

  public onContentChange(newContent: string): void {
    this.previewContent.set(newContent);
    this.saveStatus.set('Unsaved changes...');

    // Sync with Y.js
    if (this.collabService.ytext && this.collabService.ydoc) {
      const currentYText = this.collabService.ytext.toString();
      if (currentYText !== newContent) {
        this.collabService.ydoc.transact(() => {
          this.collabService.ytext!.delete(0, this.collabService.ytext!.length);
          this.collabService.ytext!.insert(0, newContent);
        });
      }
    }

    this.autoSave$.next(newContent);
  }

  public onCursorActivity(event: any): void {
    const textarea = event.target as HTMLTextAreaElement;
    if (!textarea) return;

    const cursorIndex = textarea.selectionStart;
    const textBefore = textarea.value.substring(0, cursorIndex);
    const lines = textBefore.split('\n');
    const line = lines.length;
    const column = lines[lines.length - 1].length + 1;

    this.collabService.sendCursor(line, column);
  }

  public onTitleBlur(): void {
    if (!this.currentDoc || !this.documentTitle.trim() || this.documentTitle === this.currentDoc.title) return;

    this.saveStatus.set('Renaming...');
    this.documentService.renameDocument(this.currentDoc.id, this.documentTitle.trim(), this.currentDoc.rowVersionBase64)
      .subscribe({
        next: (updated) => {
          this.currentDoc = updated;
          this.saveStatus.set('Title updated');
        },
        error: (err) => {
          if (err.status === 409) {
            alert('Concurrency Conflict: This document was renamed by another collaborator. Refreshing.');
            this.refreshDocument();
          } else {
            this.saveStatus.set('Failed to rename');
          }
        }
      });
  }

  public persistContent(content: string): void {
    if (!this.currentDoc || !this.canEdit()) return;

    this.saveStatus.set('Saving...');
    this.documentService.saveDocument(this.currentDoc.id, content, this.currentDoc.rowVersionBase64)
      .subscribe({
        next: (updated) => {
          this.currentDoc = updated;
          this.saveStatus.set('All changes saved');
        },
        error: (err) => {
          if (err.status === 409) {
            this.saveStatus.set('Conflict: Re-syncing...');
            this.refreshDocument();
          } else {
            this.saveStatus.set('Error saving');
          }
        }
      });
  }

  public refreshDocument(): void {
    if (this.currentDoc) {
      this.loadDocument(this.currentDoc.id);
    }
  }

  public toggleHistory(): void {
    this.showHistory.update(v => !v);
  }

  public onHistoricalVersionSelected(version: DocumentVersionDto): void {
    this.previewContent.set(version.content);
  }

  public onRestoreVersion(versionNumber: number): void {
    if (!this.currentDoc) return;
    if (!confirm(`Restore version ${versionNumber}? This will revert current content and create a new version checkpoint.`)) return;

    this.versionHistoryService.restoreVersion(this.currentDoc.id, versionNumber).subscribe({
      next: (doc) => {
        this.currentDoc = doc;
        this.editorContent = doc.markdownText;
        this.previewContent.set(doc.markdownText);
        this.showHistory.set(false);
        this.saveStatus.set(`Restored to v${versionNumber}`);
      },
      error: (err) => alert(err.error?.detail || 'Failed to restore version.')
    });
  }

  public isOwner(): boolean {
    return this.currentDoc?.userPermission === 2;
  }

  public canEdit(): boolean {
    return (this.currentDoc?.userPermission ?? 0) >= 1;
  }

  public goBack(): void {
    this.router.navigate(['/dashboard']);
  }
}
