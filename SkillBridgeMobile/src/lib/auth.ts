
import * as SecureStore from 'expo-secure-store';

export const API_URL = 'http://100.126.92.89:5166';

export type User = {
  userId: number;
  fullName: string;
  email: string;
  role: string;
};

export type ProfileSkill = {
  skillId: number;
  name: string;
  category?: string | null;
  level?: string | null;
};

export type Profile = {
  userId: number;
  fullName: string;
  email: string;
  role: string;
  bio?: string | null;
  education?: string | null;
  location?: string | null;
  profilePictureUrl?: string | null;
  hasCv?: boolean;
  experience?: string | null;
  specialty?: string | null;
  portfolioUrl?: string | null;
  availability?: string | null;
  rateType?: string | null;
  desiredRate?: number | null;
  createdAt?: string | null;
  skills: ProfileSkill[];
};

export type ProfileUpdate = {
  fullName: string;
  email: string;
  bio: string;
  education: string;
  location: string;
  experience: string;
  specialty: string;
  portfolioUrl: string;
  availability: string;
  rateType: string;
  desiredRate: number | null;
};


export type ProjectOwner = {
  userId: number;
  fullName: string;
  profilePictureUrl?: string | null;
  location?: string | null;
  specialty?: string | null;
};

export type ProjectSkill = {
  skillId: number;
  name: string;
  category?: string | null;
};

export type Project = {
  projectId: number;
  title: string;
  description: string;
  status: string;
  createdAt: string;
  deadline?: string | null;
  startDate?: string | null;
  endDate?: string | null;
  objectives?: string | null;
  deliverables?: string | null;
  ownerId: number;
  owner: ProjectOwner;
  skills: ProjectSkill[];
};


export type ApplicationItem = {
  applicationId: number;
  projectId: number;
  projectTitle: string;
  projectDescription: string;
  projectStatus: string;
  coverLetter?: string | null;
  status: string;
  appliedAt: string;
  ownerName: string;
};
type LoginResponse = {
  message: string;
  token: string;
  tokenType: string;
  user: User;
};

async function readResponse(response: Response) {
  const body = await response.text();

  let data: any = {};
  try {
    data = body ? JSON.parse(body) : {};
  } catch {
    data = { message: body };
  }

  if (!response.ok) {
    let message =
      data.message || data.title || `Erreur HTTP ${response.status}`;

    if (data.errors) {
      const errors = Object.values(data.errors).flat();
      if (errors.length) message = errors.join('\n');
    }

    throw new Error(message);
  }

  return data;
}

async function getToken() {
  const token = await SecureStore.getItemAsync('skillbridge_token');

  if (!token) {
    throw new Error('Aucune session active. Reconnecte-toi.');
  }

  return token;
}

async function authenticatedRequest(
  path: string,
  method = 'GET',
  body?: unknown
) {
  const token = await getToken();

  const response = await fetch(`${API_URL}${path}`, {
    method,
    headers: {
      Authorization: `Bearer ${token}`,
      Accept: 'application/json',
      ...(body ? { 'Content-Type': 'application/json' } : {}),
    },
    ...(body ? { body: JSON.stringify(body) } : {}),
  });

  return await readResponse(response);
}

async function uploadFile(
  path: string,
  uri: string,
  name: string,
  type: string
) {
  const token = await getToken();

  const formData = new FormData();

  formData.append(
    'file',
    {
      uri,
      name,
      type,
    } as any
  );

  const response = await fetch(`${API_URL}${path}`, {
    method: 'POST',
    headers: {
      Authorization: `Bearer ${token}`,
      Accept: 'application/json',
    },
    body: formData,
  });

  return await readResponse(response);
}

export async function uploadProfilePhoto(
  uri: string,
  name: string,
  type: string
) {
  return await uploadFile('/api/users/me/photo', uri, name, type);
}

export async function uploadMyCv(
  uri: string,
  name: string,
  type = 'application/pdf'
) {
  return await uploadFile('/api/users/me/cv', uri, name, type);
}

export async function getMyCvDownloadUrl() {
  const token = await getToken();

  return {
    url: `${API_URL}/api/users/me/cv`,
    headers: {
      Authorization: `Bearer ${token}`,
    },
  };
}

export async function login(email: string, password: string) {
  const response = await fetch(`${API_URL}/api/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      email: email.trim(),
      password,
    }),
  });

  const data = (await readResponse(response)) as LoginResponse;

  if (!data.token) {
    throw new Error('Le serveur ne retourne aucun token JWT.');
  }

  await SecureStore.setItemAsync('skillbridge_token', data.token);
  return data.user;
}

export async function register(values: {
  fullName: string;
  email: string;
  password: string;
  confirmPassword: string;
  bio: string;
  education: string;
  location: string;
}) {
  const response = await fetch(`${API_URL}/api/auth/register`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      fullName: values.fullName.trim(),
      email: values.email.trim(),
      password: values.password,
      confirmPassword: values.confirmPassword,
      bio: values.bio.trim() || null,
      education: values.education.trim() || null,
      location: values.location.trim() || null,
    }),
  });

  return await readResponse(response);
}

export async function getMe(): Promise<User> {
  const data = await authenticatedRequest('/api/auth/me');

  return {
    userId: Number(data.userId),
    fullName: data.fullName,
    email: data.email,
    role: data.role,
  };
}

export async function getMyProfile(): Promise<Profile> {
  const data = await authenticatedRequest('/api/users/me');

  return {
    ...data,
    userId: Number(data.userId),
    skills: Array.isArray(data.skills) ? data.skills : [],
  };
}

export async function updateMyProfile(values: ProfileUpdate) {
  return await authenticatedRequest('/api/users/me', 'PUT', {
    fullName: values.fullName.trim(),
    email: values.email.trim(),
    bio: values.bio.trim() || null,
    education: values.education.trim() || null,
    location: values.location.trim() || null,
    experience: values.experience.trim() || null,
    specialty: values.specialty.trim() || null,
    portfolioUrl: values.portfolioUrl.trim() || null,
    availability: values.availability.trim() || null,
    rateType: values.rateType.trim() || null,
    desiredRate: values.desiredRate,
  });
}

export async function getProjects(search = ''): Promise<Project[]> {
  const query = search.trim()
    ? `?search=${encodeURIComponent(search.trim())}`
    : '';

  const data = await authenticatedRequest(`/api/projects${query}`);

  return Array.isArray(data) ? data : [];
}
export async function getProject(projectId: number): Promise<Project> {
  return await authenticatedRequest(`/api/projects/${projectId}`);
}
export async function getMyApplications(): Promise<ApplicationItem[]> {
  const data = await authenticatedRequest("/api/applications/my");
  return Array.isArray(data) ? data : [];
}

export async function createApplication(
  projectId: number,
  coverLetter: string
): Promise<{ message: string; application: ApplicationItem }> {
  return await authenticatedRequest("/api/applications", "POST", {
    projectId,
    coverLetter,
  });
}

export type NotificationItem = {
  notificationId: number;
  title: string;
  message: string;
  type: string;
  createdAt: string;
  isRead: boolean;
};

export async function getNotifications(): Promise<NotificationItem[]> {
  const data = await authenticatedRequest('/api/notifications');
  return Array.isArray(data) ? data : [];
}

export async function markNotificationAsRead(
  notificationId: number
) {
  return await authenticatedRequest(
    `/api/notifications/${notificationId}/read`,
    'PUT'
  );
}

export async function markAllNotificationsAsRead() {
  return await authenticatedRequest(
    '/api/notifications/read-all',
    'PUT'
  );
}

export async function logout() {
  await SecureStore.deleteItemAsync('skillbridge_token');
}
