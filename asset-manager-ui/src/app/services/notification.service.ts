import { HttpErrorResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

/** Shows API errors to the user; uses the server's message when it sends one. */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  constructor(private snackBar: MatSnackBar) {}

  error(err: unknown, fallback: string): void {
    const body = (err as HttpErrorResponse)?.error;
    const message = typeof body === 'string' && body.trim() ? body : fallback;
    this.snackBar.open(message, 'Close', { duration: 5000 });
  }
}
