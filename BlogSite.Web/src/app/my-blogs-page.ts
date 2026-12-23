import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Blog } from './blog.model';
import { BlogService } from './blog.service';

@Component({
  imports: [DatePipe, RouterLink],
  selector: 'app-my-blogs-page',
  styleUrl: './my-blogs-page.scss',
  templateUrl: './my-blogs-page.html',
})
export class MyBlogsPage implements OnInit {
  private readonly blogService = inject(BlogService);
  private readonly router = inject(Router);

  protected readonly blogs = signal<Blog[]>([]);
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly deletingTitle = signal('');

  ngOnInit(): void {
    if (!sessionStorage.getItem('blogsite.accessToken')) {
      void this.router.navigateByUrl('/login');
      return;
    }

    this.loadBlogs();
  }

  protected loadBlogs(): void {
    this.errorMessage.set('');
    this.isLoading.set(true);
    this.blogService.getMyBlogs().subscribe({
      next: (blogs) => {
        this.blogs.set(blogs);
        this.isLoading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.isLoading.set(false);
        if (error.status === 401) {
          this.logout();
          return;
        }
        this.errorMessage.set('We could not load your blogs right now. Please try again.');
      },
    });
  }

  protected deleteBlog(blog: Blog): void {
    this.deletingTitle.set(blog.title);
    this.blogService.deleteMyBlog(blog.title).subscribe({
      next: () => {
        this.blogs.update((blogs) => blogs.filter((item) => item.id !== blog.id));
        this.deletingTitle.set('');
      },
      error: () => {
        this.deletingTitle.set('');
        this.errorMessage.set('We could not delete this blog. Please try again.');
      },
    });
  }

  protected logout(): void {
    sessionStorage.removeItem('blogsite.accessToken');
    void this.router.navigateByUrl('/');
  }
}
