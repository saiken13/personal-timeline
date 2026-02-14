export interface User {
  id: number;
  oauthProvider: string;
  oauthId: string;
  email: string;
  displayName: string;
  profileImageUrl?: string;
  createdAt: string;
  lastLoginAt: string;
  phoneNumber?: string;
  bio?: string;
}
