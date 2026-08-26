export interface UserDto {
  id: string;
  email: string;
  displayName: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresInSeconds: number;
  user: UserDto;
}

export interface DocumentDto {
  id: string;
  title: string;
  ownerId: string;
  currentVersion: number;
  markdownText: string;
  rowVersionBase64: string;
  createdAt: string;
  updatedAt: string;
  userPermission: number; // 0 = Viewer, 1 = Editor, 2 = Owner
  collaborators: CollaboratorDto[];
}

export interface DocumentSummaryDto {
  id: string;
  title: string;
  ownerId: string;
  currentVersion: number;
  createdAt: string;
  updatedAt: string;
  userPermission: number;
}

export interface CollaboratorDto {
  userId: string;
  email: string;
  displayName: string;
  permission: number;
  joinedAt: string;
}

export interface DocumentVersionDto {
  id: string;
  documentId: string;
  versionNumber: number;
  content: string;
  createdBy: string;
  createdAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface CursorPosition {
  userId: string;
  displayName: string;
  lineNumber: number;
  columnNumber: number;
  color: string;
}
