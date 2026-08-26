import { Injectable, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import * as Y from 'yjs';
import { AuthService } from './auth.service';
import { CursorPosition } from '../models/models';

export interface ActiveUser {
  userId: string;
  displayName: string;
  connectionId?: string;
  color?: string;
}

@Injectable({
  providedIn: 'root'
})
export class CollaborationService {
  private hubConnection: signalR.HubConnection | null = null;
  private readonly hubUrl = 'http://localhost:5000/hubs/collaboration';

  public ydoc: Y.Doc | null = null;
  public ytext: Y.Text | null = null;

  public activeUsers = signal<ActiveUser[]>([]);
  public remoteCursors = signal<Map<string, CursorPosition>>(new Map());
  public isConnected = signal<boolean>(false);

  private currentDocId: string | null = null;

  constructor(private authService: AuthService) {}

  public async connectAndJoin(documentId: string, initialMarkdown: string = ''): Promise<void> {
    this.currentDocId = documentId;
    this.ydoc = new Y.Doc();
    this.ytext = this.ydoc.getText('monaco');

    if (initialMarkdown && this.ytext.length === 0) {
      this.ydoc.transact(() => {
        this.ytext!.insert(0, initialMarkdown);
      }, 'initial');
    }

    // Bind Y.Doc local updates to SignalR
    this.ydoc.on('update', (update: Uint8Array, origin: any) => {
      if (origin !== 'remote' && this.hubConnection && this.hubConnection.state === signalR.HubConnectionState.Connected) {
        const base64 = this.uint8ArrayToBase64(update);
        this.hubConnection.invoke('SendYjsUpdate', this.currentDocId, base64)
          .catch(err => console.error('Failed to send Yjs update:', err));
      }
    });

    const token = this.authService.getAccessToken();

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(this.hubUrl, {
        accessTokenFactory: () => token || '',
        transport: signalR.HttpTransportType.WebSockets | signalR.HttpTransportType.LongPolling
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .build();

    this.registerEventHandlers();

    try {
      await this.hubConnection.start();
      this.isConnected.set(true);
      await this.hubConnection.invoke('JoinDocument', documentId);
    } catch (err) {
      console.error('SignalR Connection Error:', err);
      this.isConnected.set(false);
    }
  }

  public async disconnect(): Promise<void> {
    if (this.hubConnection && this.currentDocId) {
      try {
        await this.hubConnection.invoke('LeaveDocument', this.currentDocId);
      } catch {}
      await this.hubConnection.stop();
      this.hubConnection = null;
    }
    this.ydoc?.destroy();
    this.ydoc = null;
    this.ytext = null;
    this.currentDocId = null;
    this.activeUsers.set([]);
    this.remoteCursors.set(new Map());
    this.isConnected.set(false);
  }

  public sendCursor(line: number, column: number): void {
    if (!this.hubConnection || !this.currentDocId || this.hubConnection.state !== signalR.HubConnectionState.Connected) return;

    const user = this.authService.currentUser();
    if (!user) return;

    const cursor: CursorPosition = {
      userId: user.id,
      displayName: user.displayName,
      lineNumber: line,
      columnNumber: column,
      color: this.getUserColor(user.id)
    };

    this.hubConnection.invoke('UpdateCursor', this.currentDocId, cursor)
      .catch(() => {});
  }

  private registerEventHandlers(): void {
    if (!this.hubConnection) return;

    this.hubConnection.on('ReceiveYjsUpdate', (docId: string, base64Delta: string) => {
      if (docId !== this.currentDocId || !this.ydoc) return;
      const binaryDelta = this.base64ToUint8Array(base64Delta);
      Y.applyUpdate(this.ydoc, binaryDelta, 'remote');
    });

    this.hubConnection.on('UserJoined', (user: ActiveUser) => {
      this.activeUsers.update(list => {
        if (list.some(u => u.userId === user.userId)) return list;
        return [...list, { ...user, color: this.getUserColor(user.userId) }];
      });
    });

    this.hubConnection.on('UserLeft', (user: { userId: string; displayName: string }) => {
      this.activeUsers.update(list => list.filter(u => u.userId !== user.userId));
      this.remoteCursors.update(map => {
        const next = new Map(map);
        next.delete(user.userId);
        return next;
      });
    });

    this.hubConnection.on('ReceiveCursor', (docId: string, cursor: CursorPosition) => {
      if (docId !== this.currentDocId) return;
      this.remoteCursors.update(map => {
        const next = new Map(map);
        next.set(cursor.userId, cursor);
        return next;
      });
    });
  }

  private uint8ArrayToBase64(bytes: Uint8Array): string {
    let binary = '';
    const len = bytes.byteLength;
    for (let i = 0; i < len; i++) {
      binary += String.fromCharCode(bytes[i]);
    }
    return window.btoa(binary);
  }

  private base64ToUint8Array(base64: string): Uint8Array {
    const binary = window.atob(base64);
    const len = binary.length;
    const bytes = new Uint8Array(len);
    for (let i = 0; i < len; i++) {
      bytes[i] = binary.charCodeAt(i);
    }
    return bytes;
  }

  private getUserColor(userId: string): string {
    const colors = ['#f87171', '#fb923c', '#fbbf24', '#34d399', '#60a5fa', '#818cf8', '#a78bfa', '#f472b6'];
    let hash = 0;
    for (let i = 0; i < userId.length; i++) {
      hash = userId.charCodeAt(i) + ((hash << 5) - hash);
    }
    return colors[Math.abs(hash) % colors.length];
  }
}
