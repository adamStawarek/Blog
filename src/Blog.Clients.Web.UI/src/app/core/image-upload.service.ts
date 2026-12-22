import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { ApiException } from './api.generated';

/**
 * Replaces Client.createImage, because NSwag generates a method that sends files as text.
 */
@Injectable({
  providedIn: 'root'
})
export class ImageUploadService {
  constructor(private readonly _http: HttpClient) { }

  public upload(files: File[]): Observable<string[]> {
    const formData = new FormData();
    files.forEach(file => formData.append('files', file, file.name));

    return this._http.post<string[]>('/api/images', formData).pipe(
      // Same error type as in the generated client, so that GlobalErrorHandler can show the details
      catchError((error: HttpErrorResponse) => throwError(() =>
        new ApiException(error.message, error.status, JSON.stringify(error.error), {}, null)))
    );
  }
}
