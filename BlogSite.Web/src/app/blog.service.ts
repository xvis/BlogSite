import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Blog } from './blog.model';

@Injectable({ providedIn: 'root' })
export class BlogService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api/v1.0/blogsite/blogs';
  private readonly userApiUrl = '/api/v1.0/blogsite/user';

  getMyBlogs(): Observable<Blog[]> {
    return this.http.get<Blog[]>(`${this.userApiUrl}/getall`, { headers: this.authHeaders() });
  }

  createBlog(title: string, category: string, article: string): Observable<Blog> {
    return this.http.post<Blog>(
      `${this.userApiUrl}/blogs/add/${encodeURIComponent(title)}`,
      { category, article },
      { headers: this.authHeaders() },
    );
  }

  deleteMyBlog(title: string): Observable<void> {
    return this.http.delete<void>(
      `${this.userApiUrl}/delete/${encodeURIComponent(title)}`,
      { headers: this.authHeaders() },
    );
  }

  updateBlog(blog: Blog): Observable<Blog> {
    return this.http.put<Blog>(
      `${this.userApiUrl}/blogs/update/${blog.id}`,
      { title: blog.title, category: blog.category, article: blog.article },
      { headers: this.authHeaders() },
    );
  }

  search(category: string, from: string, to: string): Observable<Blog[]> {
    let params = new HttpParams().set('category', category.trim());

    if (from) {
      params = params.set('from', new Date(`${from}T00:00:00Z`).toISOString());
    }
    if (to) {
      params = params.set('to', new Date(`${to}T23:59:59.999Z`).toISOString());
    }

    return this.http.get<Blog[]>(this.apiUrl, { params });
  }

  private authHeaders(): HttpHeaders {
    const token = sessionStorage.getItem('blogsite.accessToken');
    return new HttpHeaders(token ? { Authorization: `Bearer ${token}` } : {});
  }
}
