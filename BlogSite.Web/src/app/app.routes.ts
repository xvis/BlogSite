import { Routes } from '@angular/router';
import { BlogSearchPage } from './features/blogs/pages/blog-search-page';
import { CreateBlogPage } from './features/blogs/pages/create-blog-page';
import { MyBlogsPage } from './features/blogs/pages/my-blogs-page';
import { HomePage } from './features/home/pages/home-page';
import { LoginPage } from './features/auth/pages/login-page';
import { RegisterPage } from './features/auth/pages/register-page';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
	{ path: '', component: HomePage, title: 'BlogSite | Welcome' },
	{ path: 'login', component: LoginPage, title: 'Sign In | BlogSite' },
	{ path: 'register', component: RegisterPage, title: 'Register | BlogSite' },
	{ path: 'blogs', component: BlogSearchPage, title: 'Explore Articles | BlogSite' },
	{ path: 'my-blogs', component: MyBlogsPage, title: 'My Blogs | BlogSite', canActivate: [authGuard] },
	{ path: 'create-blog', component: CreateBlogPage, title: 'Create Blog | BlogSite', canActivate: [authGuard] },
	{ path: '**', redirectTo: '' },
];
