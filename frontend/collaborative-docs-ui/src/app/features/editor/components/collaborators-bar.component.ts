import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActiveUser } from '../../../core/services/collaboration.service';

@Component({
  selector: 'app-collaborators-bar',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="collaborators-container">
      <div class="active-tag">
        <span class="pulse-dot"></span>
        <span>{{ users.length }} active</span>
      </div>

      <div class="avatar-stack">
        <div
          *ngFor="let user of users"
          class="user-avatar"
          [style.background-color]="user.color || '#0284c7'"
          [title]="user.displayName"
        >
          {{ getInitials(user.displayName) }}
        </div>
      </div>
    </div>
  `,
  styles: [`
    .collaborators-container {
      display: flex;
      align-items: center;
      gap: 0.75rem;
    }
    .active-tag {
      display: flex;
      align-items: center;
      gap: 0.4rem;
      font-size: 0.8rem;
      color: #94a3b8;
      background: #0f172a;
      padding: 0.25rem 0.6rem;
      border-radius: 9999px;
      border: 1px solid #334155;
    }
    .pulse-dot {
      width: 6px;
      height: 6px;
      background: #34d399;
      border-radius: 50%;
      box-shadow: 0 0 6px #34d399;
    }
    .avatar-stack {
      display: flex;
      align-items: center;
    }
    .user-avatar {
      width: 28px;
      height: 28px;
      border-radius: 50%;
      color: white;
      font-size: 0.75rem;
      font-weight: 700;
      display: flex;
      align-items: center;
      justify-content: center;
      margin-left: -6px;
      border: 2px solid #1e293b;
      cursor: pointer;
      transition: transform 0.2s;
    }
    .user-avatar:hover {
      transform: scale(1.15) translateY(-2px);
      z-index: 10;
    }
  `]
})
export class CollaboratorsBarComponent {
  @Input() public users: ActiveUser[] = [];

  public getInitials(name: string): string {
    if (!name) return '?';
    return name.slice(0, 2).toUpperCase();
  }
}
