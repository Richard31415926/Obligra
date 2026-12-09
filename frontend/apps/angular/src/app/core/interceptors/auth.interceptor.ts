import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthSessionService } from '../services/auth-session.service';

// Attach the current access token centrally rather than in individual feature components.
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthSessionService).session()?.token;
  if (!token) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

