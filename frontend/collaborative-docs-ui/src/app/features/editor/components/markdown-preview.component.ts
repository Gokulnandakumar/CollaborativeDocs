import { Component, Input, OnChanges, SimpleChanges, SecurityContext } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { marked } from 'marked';
import DOMPurify from 'dompurify';

@Component({
  selector: 'app-markdown-preview',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="markdown-body" [innerHTML]="renderedHtml"></div>
  `,
  styles: [`
    .markdown-body {
      padding: 1.5rem 2rem;
      color: #e2e8f0;
      line-height: 1.6;
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Helvetica, Arial, sans-serif;
      height: 100%;
      overflow-y: auto;
      box-sizing: border-box;
    }
    :host ::ng-deep h1, :host ::ng-deep h2, :host ::ng-deep h3 {
      color: #f8fafc;
      border-bottom: 1px solid #334155;
      padding-bottom: 0.3em;
      margin-top: 1.5em;
      margin-bottom: 0.5em;
    }
    :host ::ng-deep h1 { font-size: 1.8rem; }
    :host ::ng-deep h2 { font-size: 1.4rem; }
    :host ::ng-deep h3 { font-size: 1.15rem; }
    :host ::ng-deep p { margin: 0.8em 0; }
    :host ::ng-deep a { color: #38bdf8; text-decoration: none; }
    :host ::ng-deep a:hover { text-decoration: underline; }
    :host ::ng-deep code {
      background: #0f172a;
      padding: 0.2em 0.4em;
      border-radius: 4px;
      font-size: 85%;
      color: #38bdf8;
      border: 1px solid #334155;
    }
    :host ::ng-deep pre {
      background: #0f172a;
      padding: 1rem;
      border-radius: 8px;
      overflow-x: auto;
      border: 1px solid #334155;
    }
    :host ::ng-deep pre code {
      background: transparent;
      padding: 0;
      border: none;
      color: #f8fafc;
    }
    :host ::ng-deep blockquote {
      border-left: 4px solid #38bdf8;
      margin: 1em 0;
      padding: 0.5em 1em;
      background: rgba(56, 189, 248, 0.05);
      color: #94a3b8;
    }
    :host ::ng-deep ul, :host ::ng-deep ol { padding-left: 2em; margin: 0.8em 0; }
    :host ::ng-deep table {
      border-collapse: collapse;
      width: 100%;
      margin: 1em 0;
    }
    :host ::ng-deep th, :host ::ng-deep td {
      border: 1px solid #334155;
      padding: 0.5rem 0.75rem;
      text-align: left;
    }
    :host ::ng-deep th { background: #1e293b; color: #f8fafc; }
  `]
})
export class MarkdownPreviewComponent implements OnChanges {
  @Input() public markdownText: string = '';
  public renderedHtml: SafeHtml = '';

  constructor(private sanitizer: DomSanitizer) {}

  public ngOnChanges(changes: SimpleChanges): void {
    if (changes['markdownText']) {
      this.render();
    }
  }

  private render(): void {
    try {
      const rawHtml = marked.parse(this.markdownText || '') as string;
      const sanitized = DOMPurify.sanitize(rawHtml);
      this.renderedHtml = this.sanitizer.sanitize(SecurityContext.HTML, sanitized) || '';
    } catch {
      this.renderedHtml = '<p class="error">Error rendering markdown.</p>';
    }
  }
}
