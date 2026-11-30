import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, switchMap, map } from 'rxjs';
import { ApiService } from './api.service';
import { environment } from '../../../environments/environment';

export interface MediaItemDto {
  id: string;
  url: string;
  thumbnailUrl?: string;
  mimeType?: string;
  sortOrder?: number;
  /** Who shared the photo, for the credit under it in the gallery. */
  uploadedByName?: string | null;
  reviewId?: string | null;
}

interface RequestUploadResponse {
  mediaId: string;
  uploadUrl: string;
  objectKey: string;
  cdnUrl: string;
  expiresAt: string;
}

interface ConfirmUploadResponse {
  mediaId: string;
  moderationStatus: string;
  previewPath: string;
}

@Injectable({
  providedIn: 'root'
})
export class MediaService {
  constructor(private api: ApiService, private http: HttpClient) {}

  /** Full presigned flow: request URL → PUT file to storage → confirm. */
  upload(ownerType: 'Place' | 'Event' | 'User', ownerId: string, file: File): Observable<MediaItemDto> {
    return this.api.post<RequestUploadResponse>('/media/request-upload', {
      ownerType,
      ownerId,
      fileName: file.name,
      mimeType: file.type,
      fileSizeBytes: file.size
    }).pipe(
      switchMap(presigned =>
        this.http.put(presigned.uploadUrl, file, {
          headers: { 'Content-Type': file.type }
        }).pipe(
          switchMap(() => this.api.post<ConfirmUploadResponse>('/media/confirm-upload', { mediaId: presigned.mediaId })),
          // A photo waiting for review is only served through its signed preview link
          map(confirmed => ({ id: presigned.mediaId, url: this.previewUrl(confirmed.previewPath) }))
        )
      )
    );
  }

  /** Image source served through our API rather than the public bucket URL. */
  contentUrl(mediaId: string): string {
    return `${environment.apiUrl}/media/${mediaId}/content`;
  }

  /** Full URL for an API path such as a signed preview ("/media/{id}/content?expires=…&signature=…"). */
  previewUrl(previewPath: string): string {
    return `${environment.apiUrl}${previewPath}`;
  }

  getByOwner(ownerType: 'Place' | 'Event', ownerId: string): Observable<{ items: MediaItemDto[] }> {
    return this.api.get<{ items: MediaItemDto[] }>(`/media/${ownerType}/${ownerId}`).pipe(
      map(response => ({
        items: (response.items || []).map(item => ({ ...item, url: this.contentUrl(item.id) }))
      }))
    );
  }

  delete(mediaId: string): Observable<void> {
    return this.api.delete<void>(`/media/${mediaId}`);
  }
}
